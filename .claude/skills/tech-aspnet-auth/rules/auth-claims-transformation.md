---
title: Enrich Claims via IClaimsTransformation
impact: HIGH
tags: [claims, claims-transformation, authorization, aspnetcore]
---

## Enrich Claims via IClaimsTransformation

Use `IClaimsTransformation` to enrich the `ClaimsPrincipal` after token validation (e.g., loading user permissions from a database). Business logic and authorization policies then check claims — they never query permissions directly.

**Incorrect (permissions queried in each handler):**

```csharp
// Handler A
public async Task<OrderDto> Handle(GetOrderQuery query, CancellationToken ct)
{
    // Auth check duplicated in every handler — N database calls per request
    var permissions = await _permissionService.GetUserPermissionsAsync(query.UserId, ct);
    if (!permissions.Contains("orders.read"))
        throw new ForbiddenException();

    return await _orderRepo.GetByIdAsync(query.OrderId, ct);
}

// Handler B — same pattern repeated
public async Task Handle(CancelOrderCommand cmd, CancellationToken ct)
{
    var permissions = await _permissionService.GetUserPermissionsAsync(cmd.UserId, ct);
    if (!permissions.Contains("orders.cancel"))
        throw new ForbiddenException();
    // ...
}
```

**Correct (permissions loaded once via IClaimsTransformation):**

```csharp
// Registered as scoped — runs once per request after authentication
public class PermissionClaimsTransformation(
    IPermissionRepository permissionRepo) : IClaimsTransformation
{
    public async Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        if (principal.Identity?.IsAuthenticated != true) return principal;

        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var permissions = await permissionRepo.GetForUserAsync(Guid.Parse(userId));

        var identity = new ClaimsIdentity();
        foreach (var permission in permissions)
            identity.AddClaim(new Claim("permission", permission));

        principal.AddIdentity(identity);
        return principal;
    }
}

// Registration
builder.Services.AddScoped<IClaimsTransformation, PermissionClaimsTransformation>();

// Policy uses the enriched claim
options.AddPolicy("CanCancelOrders", p =>
    p.RequireClaim("permission", "orders.cancel"));

// Handler has no auth logic
public async Task Handle(CancelOrderCommand cmd, CancellationToken ct)
{
    // Authorization already enforced by [Authorize(Policy = "CanCancelOrders")]
    var order = await _orderRepo.GetByIdAsync(cmd.OrderId, ct);
    order.Cancel(cmd.Reason);
    await _uow.SaveChangesAsync(ct);
}
```

**Why it matters:**

Querying permissions in handlers creates N+1 permission database calls per request and scatters authorization logic across the entire codebase. `IClaimsTransformation` runs once per request, loads permissions into the `ClaimsPrincipal`, and makes all subsequent authorization checks in-memory.

**Guidelines:**
- Cache the permissions lookup in `IClaimsTransformation` if the permissions table is large or slow
- Consider a short-lived in-memory or Redis cache keyed by `userId` to avoid per-request DB calls
- `IClaimsTransformation` is scoped — it can safely use scoped services like `DbContext`
- Do not add PII as claims (email, phone) unless strictly necessary for authorization logic

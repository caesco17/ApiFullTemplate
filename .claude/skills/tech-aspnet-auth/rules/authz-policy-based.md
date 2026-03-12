---
title: Use Policy-Based Authorization, Not Inline Role Checks
impact: CRITICAL
tags: [authorization, policies, roles, claims, aspnetcore]
---

## Use Policy-Based Authorization, Not Inline Role Checks

Define authorization requirements as named policies using `services.AddAuthorization(options => options.AddPolicy(...))`. Apply `[Authorize(Policy = "PolicyName")]` on endpoints. Never scatter `if (User.IsInRole("Admin"))` checks across controllers and services.

**Incorrect (inline role checks scattered everywhere):**

```csharp
[HttpDelete("{id}")]
public async Task<IActionResult> DeleteOrder(Guid id, CancellationToken ct)
{
    // Authorization logic in the controller — duplicated across endpoints
    if (!User.IsInRole("Admin") && !User.IsInRole("Manager"))
        return Forbid();

    await _service.DeleteAsync(id, ct);
    return NoContent();
}

// Worse: in a service class
public async Task DeleteAsync(Guid id, ClaimsPrincipal user, CancellationToken ct)
{
    if (!user.IsInRole("Admin")) // authorization in business logic
        throw new UnauthorizedException();
}
```

**Correct (centralized policies):**

```csharp
// Program.cs — policies defined once
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("CanDeleteOrders", policy =>
        policy.RequireAuthenticatedUser()
              .RequireRole("Admin", "Manager")
              .RequireClaim("department", "operations"));

    options.AddPolicy("CanViewReports", policy =>
        policy.RequireAuthenticatedUser()
              .RequireClaim("permission", "reports.read"));

    // Custom requirements
    options.AddPolicy("SameTenantOnly", policy =>
        policy.AddRequirements(new SameTenantRequirement()));
});

// Controller — declarative, auditable
[HttpDelete("{id}")]
[Authorize(Policy = "CanDeleteOrders")]
public async Task<IActionResult> DeleteOrder(Guid id, CancellationToken ct)
{
    await _service.DeleteAsync(id, ct); // no auth check needed here
    return NoContent();
}
```

**Why it matters:**

Inline role checks are scattered across the codebase, making authorization audits require reading every controller and service. A new business rule ("managers in operations department only") requires finding and updating every check. Centralized policies are auditable in one place, testable in isolation, and consistently enforced.

**Guidelines:**
- Define all policies in `AddAuthorization` — never in controllers or services
- Use `IAuthorizationService` to imperatively check policies in services when attribute-based isn't possible
- Create `IAuthorizationRequirement` + `AuthorizationHandler<T>` for complex business rules (e.g., "owns the resource")
- Apply `[Authorize]` at the controller class level, override with `[Authorize(Policy = "...")]` or `[AllowAnonymous]` at action level
- Write unit tests for `AuthorizationHandler<T>` implementations using `AuthorizationHandlerContext` directly

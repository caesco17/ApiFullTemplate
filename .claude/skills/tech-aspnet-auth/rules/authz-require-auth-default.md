---
title: Require Authentication by Default, Opt Out Explicitly
impact: HIGH
tags: [authorization, security, fallback-policy, aspnetcore]
---

## Require Authentication by Default, Opt Out Explicitly

Set a fallback authorization policy that requires authenticated users on all endpoints. Mark public endpoints explicitly with `[AllowAnonymous]`. This "secure by default" approach prevents accidentally exposing new endpoints without authentication.

**Incorrect (opt-in security — easy to forget):**

```csharp
// Developer adds a new endpoint and forgets [Authorize]
app.MapPost("/admin/reports/export", async (IReportService svc, CancellationToken ct) =>
{
    // No [Authorize] — publicly accessible by accident!
    return TypedResults.Ok(await svc.ExportAllDataAsync(ct));
});
```

**Correct (fallback policy — secure by default):**

```csharp
// Program.cs — fallback policy requires authentication on everything
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

// New endpoint is automatically protected — no [Authorize] needed
app.MapPost("/admin/reports/export", async (IReportService svc, CancellationToken ct) =>
    TypedResults.Ok(await svc.ExportAllDataAsync(ct)));

// Explicit opt-out for public endpoints
app.MapGet("/health/live", () => TypedResults.Ok())
    .AllowAnonymous();

app.MapPost("/auth/token", async ([FromBody] LoginRequest req, IAuthService svc, CancellationToken ct) =>
    TypedResults.Ok(await svc.IssueTokenAsync(req, ct)))
    .AllowAnonymous();

app.MapGet("/", () => "Order Service API v1").AllowAnonymous();
```

**Why it matters:**

Opt-in authorization (adding `[Authorize]` manually) means any new endpoint is public by default until someone remembers to add the attribute. In a team environment, under deadline pressure, this gets forgotten. A fallback policy inverts the default — all endpoints are protected, and developers must consciously decide to make something public.

**Guidelines:**
- Set `FallbackPolicy` in `AddAuthorization` — this applies to all endpoints including Minimal APIs
- Always mark health check endpoints with `.AllowAnonymous()` — they must be reachable from within the cluster without auth
- Mark `/auth/token`, `/auth/refresh`, and similar endpoints with `[AllowAnonymous]` explicitly
- Document why an endpoint is public in a comment when using `[AllowAnonymous]`
- In Controllers, apply `[Authorize]` at the class level and `[AllowAnonymous]` at specific action level as needed

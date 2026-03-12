---
title: Register Middleware in Security-First Order
impact: HIGH
tags: [middleware, security, aspnetcore, pipeline]
---

## Register Middleware in Security-First Order

ASP.NET Core middleware executes in registration order. Always register exception handling first (outermost wrapper), then HTTPS redirection, then routing, then authentication, then authorization, then endpoints. Wrong order causes security bypasses or unhandled exceptions leaking stack traces.

**Incorrect (auth before routing, no exception handler):**

```csharp
var app = builder.Build();

app.UseAuthentication(); // wrong — routing not established yet
app.UseAuthorization();
app.UseHttpsRedirection();
app.UseRouting();
app.MapControllers();

app.Run();
```

**Correct (security-first order):**

```csharp
var app = builder.Build();

// 1. Exception handler — outermost, catches everything below
app.UseExceptionHandler("/error");

// 2. HTTPS redirect — before any processing
app.UseHttpsRedirection();

// 3. Static files (if any) — before routing overhead
app.UseStaticFiles();

// 4. Routing — establishes endpoint context for auth
app.UseRouting();

// 5. Authentication — identifies the caller
app.UseAuthentication();

// 6. Authorization — checks caller's permissions for the matched endpoint
app.UseAuthorization();

// 7. Endpoints — actual request handling
app.MapControllers();
// or for Minimal APIs:
app.MapGroup("/api").MapOrderEndpoints().MapCustomerEndpoints();

app.Run();
```

**Why it matters:**

If `UseAuthentication()` is called before `UseRouting()`, authentication runs without an established endpoint context, so endpoint-level auth metadata (policies, `[AllowAnonymous]`) is unavailable. If there's no exception handler, unhandled exceptions bubble up as 500 responses that may include stack traces visible to clients.

**Guidelines:**
- Always put `UseExceptionHandler` or `UseDeveloperExceptionPage` first
- `UseAuthentication()` must come before `UseAuthorization()`
- Both auth middlewares must come after `UseRouting()`
- For Minimal APIs in .NET 8+, `UseRouting()` is implicit — but auth order still applies
- Use `app.MapHealthChecks("/health/live").AllowAnonymous()` to explicitly allow health endpoints without auth

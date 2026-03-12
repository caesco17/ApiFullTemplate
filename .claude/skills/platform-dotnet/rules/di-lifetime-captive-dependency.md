---
title: Never Inject Scoped Into Singleton
impact: HIGH
tags: [dependency-injection, lifetime, scoped, singleton, dotnet]
---

## Never Inject Scoped Into Singleton

A singleton service that depends on a scoped service captures the scoped instance for the application's lifetime — this is called a "captive dependency." The scoped service is never released between requests, causing stale data, thread-safety bugs, and resource leaks.

**Incorrect (captive dependency):**

```csharp
// Registered as Singleton
public class OrderCacheService(AppDbContext dbContext) // DbContext is Scoped!
{
    public async Task<Order?> GetAsync(Guid id, CancellationToken ct)
    {
        // dbContext is the same instance for the life of the app
        // Data becomes stale, DbContext tracks every entity ever loaded
        return await dbContext.Orders.FindAsync([id], ct);
    }
}

// Registration
builder.Services.AddSingleton<OrderCacheService>(); // Bug: captures Scoped DbContext
builder.Services.AddDbContext<AppDbContext>(); // Scoped by default
```

**Correct (use IServiceScopeFactory for scoped access in singletons):**

```csharp
// Registered as Singleton
public class OrderCacheService(IServiceScopeFactory scopeFactory)
{
    public async Task<Order?> GetAsync(Guid id, CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await dbContext.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == id, ct);
        // Scope (and DbContext) disposed here — no leak
    }
}
```

**Why it matters:**

A captive `DbContext` in a singleton holds a database connection and change tracker for the entire application lifetime. It causes stale query results (cached tracked entities), `ObjectDisposedException` on concurrent requests, and eventual connection pool exhaustion. ASP.NET Core's startup validation (`ValidateOnStart()`) can detect this at startup — enable it in development.

**Guidelines:**
- Singleton → can depend on: Singleton, Transient (careful with stateful transients)
- Scoped → can depend on: Scoped, Transient, Singleton
- Transient → can depend on: anything
- Enable DI validation: `builder.Services.BuildServiceProvider(validateScopes: true)` in development
- If a singleton truly needs scoped access, inject `IServiceScopeFactory` and create/dispose scopes explicitly

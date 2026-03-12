---
title: Disable Lazy Loading and Use Explicit Includes
impact: HIGH
tags: [efcore, lazy-loading, n-plus-one, performance]
---

## Disable Lazy Loading and Use Explicit Includes

Disable lazy loading in `DbContext` options. Never install `Microsoft.EntityFrameworkCore.Proxies`. Explicitly load related data using `Include()` and `ThenInclude()` where needed.

**Incorrect (lazy loading causes N+1):**

```csharp
// Lazy loading enabled via proxies or UseLazyLoadingProxies()
public async Task<List<OrderSummaryDto>> GetPendingOrdersAsync(CancellationToken ct)
{
    var orders = await _dbContext.Orders
        .Where(o => o.Status == OrderStatus.Pending)
        .ToListAsync(ct);

    return orders.Select(o => new OrderSummaryDto(
        o.Id,
        o.Customer.Name,   // triggers SELECT for each order's Customer
        o.Items.Count      // triggers SELECT for each order's Items
    )).ToList();
    // Result: 1 + N + N queries for N orders
}
```

**Correct (explicit includes — single query):**

```csharp
// DbContext setup
protected override void OnConfiguring(DbContextOptionsBuilder options)
{
    options.UseSqlServer(connectionString);
    // LazyLoadingProxies NOT added — lazy loading disabled by default
}

// Query with explicit includes
public async Task<List<OrderSummaryDto>> GetPendingOrdersAsync(CancellationToken ct)
{
    return await _dbContext.Orders
        .AsNoTracking()
        .Include(o => o.Customer)          // JOIN — single query
        .Include(o => o.Items)             // JOIN — still single query
        .Where(o => o.Status == OrderStatus.Pending)
        .Select(o => new OrderSummaryDto(o.Id, o.Customer.Name, o.Items.Count))
        .ToListAsync(ct);
    // Result: 1 query with JOINs
}
```

**Why it matters:**

Lazy loading silently generates one database query per navigation property access in a loop. For a list of 100 orders each with Customer and Items, this is 201 queries instead of 1. This is invisible in unit tests (which use mock repositories) and in development with small datasets, but causes severe performance degradation in production.

**Guidelines:**
- Never add `UseLazyLoadingProxies()` to DbContext options
- Include only what you need for the specific query — over-including is wasteful
- For projections with `.Select(o => new Dto(...))`, EF Core generates efficient SQL without full entity loading
- For complex inclusion trees, consider split queries: `AsSplitQuery()` to avoid cartesian explosion
- If you access a navigation property that wasn't included, EF Core throws `InvalidOperationException` (better than silent N+1)

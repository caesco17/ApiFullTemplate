---
title: Use AsNoTracking for Read-Only Queries
impact: HIGH
tags: [efcore, asnotracking, performance, read-model]
---

## Use AsNoTracking for Read-Only Queries

Append `.AsNoTracking()` to all queries that won't call `SaveChanges()` on their results. This tells EF Core not to populate the change tracker with snapshot data for these entities.

**Incorrect (tracking on read-only query):**

```csharp
// Endpoint returns data to the client — SaveChanges is never called
public async Task<List<OrderDto>> GetOrderHistoryAsync(Guid customerId, CancellationToken ct)
{
    // EF Core creates snapshots of every loaded entity for change detection
    var orders = await _dbContext.Orders
        .Include(o => o.Items)
        .Where(o => o.CustomerId == customerId)
        .ToListAsync(ct);

    return orders.Select(o => new OrderDto(o.Id, o.Total, o.CreatedAt)).ToList();
}
```

**Correct (no tracking for reads):**

```csharp
public async Task<List<OrderDto>> GetOrderHistoryAsync(Guid customerId, CancellationToken ct)
{
    return await _dbContext.Orders
        .AsNoTracking() // skip change tracking — entities are read-only
        .Include(o => o.Items)
        .Where(o => o.CustomerId == customerId)
        .Select(o => new OrderDto(o.Id, o.Total, o.CreatedAt)) // project directly
        .ToListAsync(ct);
}

// Even better: configure AsNoTracking as default for query-only DbContext
public class ReadModelDbContext(DbContextOptions options) : DbContext(options)
{
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        => optionsBuilder.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);
}
```

**Why it matters:**

The EF Core change tracker stores a snapshot of every loaded entity to detect changes at `SaveChanges()`. For read-only queries, this snapshot is wasted memory and CPU. `AsNoTracking()` can reduce query execution time by 20-40% on large result sets and significantly reduces memory pressure in high-throughput read paths.

**Guidelines:**
- Use `AsNoTracking()` on all read endpoints, query handlers (CQRS), and reporting queries
- Omit `AsNoTracking()` only when you plan to modify the entity and call `SaveChanges()`
- For command handlers that load and modify an aggregate, do NOT use `AsNoTracking()`
- Consider a separate `ReadDbContext` with `UseQueryTrackingBehavior(NoTracking)` for the read side of CQRS
- Direct `.Select(o => new Dto(...))` projections are always no-tracking regardless of the setting

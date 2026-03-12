---
title: Avoid Multiple Enumeration of IEnumerable
impact: MEDIUM
tags: [linq, performance, collections, ienumerable, csharp]
---

## Avoid Multiple Enumeration of IEnumerable

Never enumerate an `IEnumerable<T>` more than once without materializing it first with `.ToList()` or `.ToArray()`. Each enumeration executes the entire query — which may be a database round-trip, a network call, or an expensive computation.

**Incorrect (multiple enumeration):**

```csharp
public async Task ProcessOrdersAsync(IEnumerable<Order> orders, CancellationToken ct)
{
    // First enumeration — executes query
    if (!orders.Any())
        return;

    // Second enumeration — executes the same query again
    var count = orders.Count();

    // Third enumeration — executes yet again
    foreach (var order in orders)
        await ProcessAsync(order, ct);
}
```

**Correct (materialize once):**

```csharp
public async Task ProcessOrdersAsync(IEnumerable<Order> orders, CancellationToken ct)
{
    var orderList = orders.ToList(); // single enumeration

    if (orderList.Count == 0)
        return;

    _logger.LogInformation("Processing {Count} orders", orderList.Count);

    foreach (var order in orderList)
        await ProcessAsync(order, ct);
}

// When receiving from EF Core, prefer IQueryable for server-side filtering
public async Task<List<OrderDto>> GetPendingOrdersAsync(CancellationToken ct)
{
    return await _dbContext.Orders
        .AsNoTracking()
        .Where(o => o.Status == OrderStatus.Pending)
        .Select(o => new OrderDto(o.Id, o.Total))
        .ToListAsync(ct); // single enumeration, all filtering on DB side
}
```

**Why it matters:**

Multiple enumeration of a deferred `IEnumerable<T>` backed by a database query executes that query multiple times. This causes silent N+1 data access bugs that are invisible in unit tests but cause significant performance degradation in production. Roslyn analyzer `ReSharper/Rider` and `Microsoft.CodeAnalysis.NetAnalyzers` can detect multiple enumeration at compile time.

**Guidelines:**
- Materialize with `.ToList()` or `.ToArray()` when you need to iterate more than once or check `.Count`/`.Any()`
- Prefer `IReadOnlyList<T>` or `IReadOnlyCollection<T>` as parameter types when callers should not mutate the collection
- Return `IQueryable<T>` from repository methods only when the caller will apply further filtering before materializing
- Use `.Count` property (not `.Count()` method) on already-materialized lists — it's O(1)
- Enable the `CA1851` (multiple enumerations) analyzer in your `.editorconfig`

---
title: Propagate CancellationToken Through Async Chains
impact: CRITICAL
tags: [async, cancellation, performance, dotnet]
---

## Propagate CancellationToken Through Async Chains

Every async method that calls another async method must accept and forward a `CancellationToken`. In ASP.NET Core, the token comes from `HttpContext.RequestAborted` or the action parameter. Pass it through to all inner calls: database queries, HTTP client requests, message publishing.

**Incorrect (cancellation ignored):**

```csharp
public async Task<OrderDto> GetOrderAsync(Guid id)
{
    // No CancellationToken parameter — cannot be cancelled
    var order = await _dbContext.Orders.FindAsync(id); // ignores cancellation
    var customer = await _httpClient.GetFromJsonAsync<CustomerDto>($"/customers/{order.CustomerId}");
    return _mapper.Map<OrderDto>(order, customer);
}
```

**Correct (cancellation propagated):**

```csharp
public async Task<OrderDto> GetOrderAsync(Guid id, CancellationToken ct)
{
    var order = await _dbContext.Orders.FindAsync([id], ct);
    var customer = await _httpClient.GetFromJsonAsync<CustomerDto>(
        $"/customers/{order.CustomerId}", ct);
    return _mapper.Map<OrderDto>(order, customer);
}

// ASP.NET Core controller — token comes from the framework
[HttpGet("{id}")]
public async Task<ActionResult<OrderDto>> GetOrder(Guid id, CancellationToken ct)
{
    var result = await _orderService.GetOrderAsync(id, ct);
    return Ok(result);
}
```

**Why it matters:**

Without cancellation propagation, cancelled HTTP requests (client disconnects, gateway timeouts) leave orphaned threads holding database connections and running computations. Under load, this depletes the thread pool and connection pool, causing cascading failures. With proper propagation, cancelled requests are immediately terminated at every layer.

**Guidelines:**
- Add `CancellationToken ct` as the last parameter on every `async Task` method
- Forward `ct` to every awaitable call: `ToListAsync(ct)`, `GetFromJsonAsync(..., ct)`, `PublishAsync(..., ct)`
- In ASP.NET Core, bind the token from the action parameter — the framework injects `HttpContext.RequestAborted` automatically
- In background services (`IHostedService`), use the `stoppingToken` from `ExecuteAsync`
- Never use `CancellationToken.None` except in test setup code

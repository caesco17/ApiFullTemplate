---
title: Strictly Separate Commands From Queries
impact: HIGH
tags: [cqrs, commands, queries, separation, mediatr]
---

## Strictly Separate Commands From Queries

Commands (`IRequest<TResult>` or `IRequest`) mutate state and return nothing or a minimal result. Queries (`IRequest<TResult>`) read state and must never mutate state. Name them clearly with `Command` and `Query` suffixes.

**Incorrect (mixed command/query — mutation in read path):**

```csharp
// Command that returns full domain data — mixing write and read
public record UpdateOrderCommand(Guid OrderId, string Description) : IRequest<OrderDto>;

// Handler returns domain data from write side — forces loading full entity for response
public class UpdateOrderHandler : IRequestHandler<UpdateOrderCommand, OrderDto>
{
    public async Task<OrderDto> Handle(UpdateOrderCommand cmd, CancellationToken ct)
    {
        var order = await _repo.GetByIdAsync(cmd.OrderId, ct);
        order.UpdateDescription(cmd.Description);
        await _uow.SaveChangesAsync(ct);
        return _mapper.Map<OrderDto>(order); // reading after writing — wrong
    }
}

// Query with side effect
public record GetOrderQuery(Guid OrderId) : IRequest<OrderDto>;
// Handler that increments a view counter — query should never mutate!
```

**Correct (strict separation):**

```csharp
// Command — mutates state, returns minimal result (just the ID)
public record PlaceOrderCommand(Guid CustomerId, IReadOnlyList<OrderItemDto> Items)
    : IRequest<Guid>;

public class PlaceOrderHandler(IOrderRepository repo, IUnitOfWork uow)
    : IRequestHandler<PlaceOrderCommand, Guid>
{
    public async Task<Guid> Handle(PlaceOrderCommand cmd, CancellationToken ct)
    {
        var order = Order.Place(cmd.CustomerId, cmd.Items);
        await repo.AddAsync(order, ct);
        await uow.SaveChangesAsync(ct);
        return order.Id.Value; // return new ID only — client fetches full state separately
    }
}

// Query — reads state, never mutates
public record GetOrderByIdQuery(Guid OrderId) : IRequest<OrderDto?>;

public class GetOrderByIdHandler(IDbConnectionFactory db)
    : IRequestHandler<GetOrderByIdQuery, OrderDto?>
{
    public async Task<OrderDto?> Handle(GetOrderByIdQuery query, CancellationToken ct)
    {
        // Use Dapper or EF Core AsNoTracking — never SaveChanges
        var order = await db.QueryFirstOrDefaultAsync<OrderDto>(
            "SELECT id, customer_id, total, status FROM orders WHERE id = @Id",
            new { Id = query.OrderId });
        return order;
    }
}
```

**Why it matters:**

Mixed commands/queries make the system unpredictable — queries that mutate state cannot be cached, retried safely, or run on read replicas. Commands that return full domain data force the write side to couple to read model concerns. Strict separation enables independent optimization, scaling, and caching of reads and writes.

**Guidelines:**
- Commands return nothing (`IRequest`) or a minimal result (`IRequest<Guid>`) — never full DTOs
- Clients that need data after a command execute a separate query (HTTP redirect or second request)
- Query handlers use `AsNoTracking()` or Dapper — they never call `SaveChanges()`
- Marker interfaces help: `ICommand : IRequest`, `ICommand<T> : IRequest<T>`, `IQuery<T> : IRequest<T>`
- Pipeline behaviors can use the marker interface to apply transaction behavior only to commands

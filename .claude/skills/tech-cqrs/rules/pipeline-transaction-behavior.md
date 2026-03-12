---
title: Wrap Commands in Transactions via Pipeline Behavior
impact: HIGH
tags: [pipeline, transactions, unitofwork, mediatr, cqrs]
---

## Wrap Commands in Transactions via Pipeline Behavior

Create a `TransactionBehavior<TRequest, TResponse>` that wraps command handlers in a database transaction. Apply it only to commands (not queries) using a marker interface. Commands that fail mid-execution roll back automatically.

**Incorrect (manual transaction management in each handler):**

```csharp
public class PlaceOrderHandler : IRequestHandler<PlaceOrderCommand, Guid>
{
    public async Task<Guid> Handle(PlaceOrderCommand cmd, CancellationToken ct)
    {
        // Duplicated in every write handler — easy to miss exception paths
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(ct);
        try
        {
            var order = Order.Place(cmd.CustomerId, cmd.Items);
            await _repo.AddAsync(order, ct);
            await _dbContext.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return order.Id.Value;
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }
}
```

**Correct (transaction behavior wraps all commands automatically):**

```csharp
// Marker interface — commands opt in to transactional behavior
public interface ITransactionalCommand { }

public record PlaceOrderCommand(Guid CustomerId, IReadOnlyList<OrderItemDto> Items)
    : IRequest<Guid>, ITransactionalCommand;

// Pipeline behavior — opens transaction only for ITransactionalCommand
public class TransactionBehavior<TRequest, TResponse>(AppDbContext dbContext)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken ct)
    {
        if (request is not ITransactionalCommand)
            return await next(); // pass through for queries

        var strategy = dbContext.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(ct);
            try
            {
                var response = await next();
                await transaction.CommitAsync(ct);
                return response;
            }
            catch
            {
                await transaction.RollbackAsync(ct);
                throw;
            }
        });
    }
}

// Registration — after ValidationBehavior, before handler
builder.Services.AddMediatR(cfg =>
{
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(TransactionBehavior<,>));
});

// Handler — no transaction code needed
public class PlaceOrderHandler : IRequestHandler<PlaceOrderCommand, Guid>
{
    public async Task<Guid> Handle(PlaceOrderCommand cmd, CancellationToken ct)
    {
        var order = Order.Place(cmd.CustomerId, cmd.Items);
        await _repo.AddAsync(order, ct);
        await _uow.SaveChangesAsync(ct); // commit happens in TransactionBehavior
        return order.Id.Value;
    }
}
```

**Why it matters:**

Manual transaction management in handlers is duplicated and error-prone — forgetting the catch/rollback block leaves partial writes in the database. Using `CreateExecutionStrategy()` ensures compatibility with SQL Server connection resiliency (automatic retry on transient failures). The pipeline behavior guarantees consistent transaction semantics across all commands.

**Guidelines:**
- Register `TransactionBehavior` after `ValidationBehavior` — validate before opening a transaction
- Use `ITransactionalCommand` marker on all commands that write to the database
- Use `CreateExecutionStrategy()` for SQL Server to support automatic retry policies
- Queries (`IQuery<T>`) must never implement `ITransactionalCommand`
- For distributed transactions across services, implement the Outbox pattern instead

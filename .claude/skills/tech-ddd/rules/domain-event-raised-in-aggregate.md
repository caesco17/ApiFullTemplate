---
title: Raise Domain Events Inside Aggregate Methods
impact: HIGH
tags: [domain-events, aggregates, side-effects, decoupling, ddd]
---

## Raise Domain Events Inside Aggregate Methods

Aggregate methods collect domain events in a private list. A base class exposes `IReadOnlyList<IDomainEvent> DomainEvents`. The infrastructure layer (DbContext interceptor or Unit of Work) dispatches events after `SaveChanges()` commits.

**Incorrect (events published from application service before commit):**

```csharp
// Application service — publishes event before or during transaction
public async Task Handle(PlaceOrderCommand cmd, CancellationToken ct)
{
    var order = Order.Place(cmd.CustomerId, cmd.Items);
    await _orderRepo.AddAsync(order, ct);

    // Published before SaveChanges — if commit fails, email is sent but no order exists
    await _mediator.Publish(new OrderPlacedEvent(order.Id, order.CustomerId), ct);

    await _uow.SaveChangesAsync(ct);
}
```

**Correct (events collected in aggregate, dispatched after commit):**

```csharp
// Base class for all aggregates
public abstract class AggregateRoot
{
    private readonly List<IDomainEvent> _domainEvents = [];
    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected void AddDomainEvent(IDomainEvent @event) => _domainEvents.Add(@event);
    public void ClearDomainEvents() => _domainEvents.Clear();
}

// Aggregate raises event internally
public class Order : AggregateRoot
{
    public static Order Place(Guid customerId, IReadOnlyList<OrderItemDto> items)
    {
        var order = new Order { Id = Guid.NewGuid(), CustomerId = customerId };
        foreach (var item in items) order.AddItem(item);
        order.AddDomainEvent(new OrderPlacedEvent(order.Id, customerId, DateTime.UtcNow));
        return order;
    }
}

// DbContext — dispatches events after commit
public class AppDbContext(DbContextOptions options, IMediator mediator) : DbContext(options)
{
    public override async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        var result = await base.SaveChangesAsync(ct); // commit first

        // Dispatch events only after successful commit
        var events = ChangeTracker.Entries<AggregateRoot>()
            .SelectMany(e => e.Entity.DomainEvents)
            .ToList();

        foreach (var aggregate in ChangeTracker.Entries<AggregateRoot>())
            aggregate.Entity.ClearDomainEvents();

        foreach (var @event in events)
            await mediator.Publish(@event, ct);

        return result;
    }
}
```

**Why it matters:**

Publishing events before the transaction commits creates inconsistency: side effects (email notifications, read model updates, downstream service calls) can execute even if the transaction rolls back. Dispatching after commit guarantees that events only fire when the state change is durably persisted.

**Guidelines:**
- Always commit the transaction before dispatching domain events
- For cross-service consistency, consider the Transactional Outbox pattern (persist events to DB in same transaction, dispatch via background worker)
- Domain events are named in past tense: `OrderPlacedEvent`, `OrderShippedEvent`, `PaymentReceivedEvent`
- Keep event payloads minimal — include the aggregate ID and key facts, not the entire aggregate state
- Domain event handlers should be idempotent — they may be called more than once in failure scenarios

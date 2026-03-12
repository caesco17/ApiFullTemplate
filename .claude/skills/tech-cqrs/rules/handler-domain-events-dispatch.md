---
title: Dispatch Domain Events After SaveChanges
impact: HIGH
tags: [domain-events, mediatr, notifications, after-commit, cqrs]
---

## Dispatch Domain Events After SaveChanges

After calling `SaveChangesAsync()`, collect domain events from all tracked aggregates and publish them as MediatR `INotification` instances. Do this in a `SaveChangesInterceptor` or by overriding `SaveChangesAsync` in `DbContext` — never manually in each handler.

**Incorrect (manual dispatch before commit in handler):**

```csharp
public class PlaceOrderHandler : IRequestHandler<PlaceOrderCommand, Guid>
{
    public async Task<Guid> Handle(PlaceOrderCommand cmd, CancellationToken ct)
    {
        var order = Order.Place(cmd.CustomerId, cmd.Items);
        await _repo.AddAsync(order, ct);

        // Published BEFORE SaveChanges — if commit fails, email sent but no order saved!
        await _mediator.Publish(new OrderPlacedNotification(order.Id), ct);

        await _uow.SaveChangesAsync(ct);
        return order.Id.Value;
    }
}
```

**Correct (dispatch via DbContext override — after commit):**

```csharp
// Domain event → MediatR notification mapping
public record OrderPlacedEvent(Guid OrderId, Guid CustomerId) : IDomainEvent, INotification;

// DbContext — dispatches events atomically after successful commit
public class AppDbContext(DbContextOptions options, IMediator mediator) : DbContext(options)
{
    public override async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        // Collect events BEFORE save (entities may be detached after)
        var domainEvents = ChangeTracker
            .Entries<AggregateRoot>()
            .SelectMany(e => e.Entity.DomainEvents)
            .ToList();

        // Commit to database first
        var result = await base.SaveChangesAsync(ct);

        // Clear events after successful commit
        foreach (var entry in ChangeTracker.Entries<AggregateRoot>())
            entry.Entity.ClearDomainEvents();

        // Dispatch only after commit — side effects are guaranteed consistent
        foreach (var @event in domainEvents)
            await mediator.Publish(@event, ct);

        return result;
    }
}

// Handler for domain event — runs after commit
public class SendOrderConfirmationEmailHandler(IEmailService emailService)
    : INotificationHandler<OrderPlacedEvent>
{
    public async Task Handle(OrderPlacedEvent notification, CancellationToken ct)
        => await emailService.SendOrderConfirmationAsync(notification.OrderId, ct);
}

// PlaceOrderHandler — no event dispatch code needed
public class PlaceOrderHandler : IRequestHandler<PlaceOrderCommand, Guid>
{
    public async Task<Guid> Handle(PlaceOrderCommand cmd, CancellationToken ct)
    {
        var order = Order.Place(cmd.CustomerId, cmd.Items); // raises OrderPlacedEvent internally
        await _repo.AddAsync(order, ct);
        await _uow.SaveChangesAsync(ct); // commits, then dispatches events automatically
        return order.Id.Value;
    }
}
```

**Why it matters:**

Dispatching events before the transaction commits creates a race condition: if the database commit fails, side effects (emails, downstream API calls, read model updates) have already executed against a state that doesn't exist. Post-commit dispatch guarantees side effects only fire when the state change is durable.

**Guidelines:**
- Collect domain events before `base.SaveChangesAsync()` — entities may be detached after save
- Clear domain events after collection to prevent duplicate dispatch on multiple saves in one request
- For guaranteed-once delivery across service restarts, implement the Transactional Outbox pattern
- Notification handlers should be idempotent — they may run more than once in failure/retry scenarios
- Use `INotificationHandler<T>` for in-process side effects; use the Outbox for cross-service integration events

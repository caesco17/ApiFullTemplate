---
title: Enforce All Invariants Inside the Aggregate
impact: CRITICAL
tags: [aggregate, invariants, domain, encapsulation, ddd]
---

## Enforce All Invariants Inside the Aggregate

All business rules and state changes for an aggregate must go through its methods. Never expose public setters or modify aggregate state from outside the aggregate. External code calls domain methods that validate preconditions and raise domain events.

**Incorrect (public setters, state mutated from outside):**

```csharp
// Aggregate with public setters — anyone can put it in an invalid state
public class Order
{
    public Guid Id { get; set; }
    public OrderStatus Status { get; set; } // public setter!
    public List<OrderItem> Items { get; set; } = []; // mutable collection!
    public DateTime? ShippedAt { get; set; }
}

// Application service — business logic outside the aggregate
public async Task ShipOrderAsync(Guid orderId, CancellationToken ct)
{
    var order = await _repo.GetByIdAsync(orderId, ct);
    // No validation that order is confirmed before shipping!
    order.Status = OrderStatus.Shipped; // bypasses invariants
    order.ShippedAt = DateTime.UtcNow;
    await _uow.SaveChangesAsync(ct);
}
```

**Correct (domain methods enforce invariants):**

```csharp
public class Order
{
    public Guid Id { get; private set; }
    public OrderStatus Status { get; private set; }
    public DateTime? ShippedAt { get; private set; }
    private readonly List<OrderItem> _items = [];
    public IReadOnlyList<OrderItem> Items => _items.AsReadOnly();
    private readonly List<IDomainEvent> _domainEvents = [];
    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    // Domain method — enforces invariants
    public void Ship(DateTime shippedAt, string trackingNumber)
    {
        if (Status != OrderStatus.Confirmed)
            throw new DomainException($"Cannot ship order in status {Status}");
        if (shippedAt > DateTime.UtcNow.AddMinutes(1))
            throw new DomainException("Shipped date cannot be in the future");

        Status = OrderStatus.Shipped;
        ShippedAt = shippedAt;
        _domainEvents.Add(new OrderShippedEvent(Id, shippedAt, trackingNumber));
    }
}

// Application handler — thin orchestration
public async Task Handle(ShipOrderCommand cmd, CancellationToken ct)
{
    var order = await _repo.GetByIdAsync(cmd.OrderId, ct);
    order.Ship(cmd.ShippedAt, cmd.TrackingNumber); // domain validates
    await _uow.SaveChangesAsync(ct);
}
```

**Why it matters:**

Public setters allow any layer of the application to put the aggregate in an invalid state (e.g., shipping an unconfirmed order). Business invariants become invisible — scattered across services rather than centralized in the domain model. Domain methods are the single authoritative enforcement point.

**Guidelines:**
- Use `private set` or `init` on all aggregate properties
- Provide `private` or `protected` constructors; expose static factory methods like `Order.Place(...)` for creation
- Every state transition is a domain method with precondition validation at the top
- Aggregate root manages the lifecycle of its child entities — never modify child entities directly from outside
- Clear `DomainEvents` after dispatching: `order.ClearDomainEvents()`

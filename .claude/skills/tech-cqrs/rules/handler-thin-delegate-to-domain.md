---
title: Keep Handlers Thin — Delegate to Domain
impact: HIGH
tags: [handler, domain, mediatr, business-logic, cqrs]
---

## Keep Handlers Thin — Delegate to Domain

Handlers orchestrate: load aggregate, call domain method, persist, return result. Never place business logic (calculations, rules, validations, branching) inside handlers. Business logic belongs in domain entities and domain services.

**Incorrect (business logic inside the handler):**

```csharp
public class PlaceOrderHandler : IRequestHandler<PlaceOrderCommand, Guid>
{
    public async Task<Guid> Handle(PlaceOrderCommand cmd, CancellationToken ct)
    {
        // Business logic in handler — untestable without full DI setup
        if (cmd.Items.Count == 0)
            throw new DomainException("Order must have at least one item");

        var customer = await _customerRepo.GetByIdAsync(cmd.CustomerId, ct);
        if (!customer.IsActive)
            throw new DomainException("Cannot place order for inactive customer");

        // Discount calculation directly in handler — belongs in domain
        var total = cmd.Items.Sum(i => i.UnitPrice * i.Quantity);
        if (cmd.DiscountCode == "VIP10")
            total *= 0.90m;

        var order = new Order
        {
            CustomerId = cmd.CustomerId,
            Total = total,
            Status = OrderStatus.Pending
        };

        await _orderRepo.AddAsync(order, ct);
        await _uow.SaveChangesAsync(ct);
        return order.Id;
    }
}
```

**Correct (handler orchestrates, domain does the work):**

```csharp
public class PlaceOrderHandler(
    ICustomerRepository customerRepo,
    IOrderRepository orderRepo,
    IPricingService pricingService,
    IUnitOfWork uow)
    : IRequestHandler<PlaceOrderCommand, Guid>
{
    public async Task<Guid> Handle(PlaceOrderCommand cmd, CancellationToken ct)
    {
        // 1. Load
        var customer = await customerRepo.GetByIdAsync(new CustomerId(cmd.CustomerId), ct)
            ?? throw new NotFoundException($"Customer {cmd.CustomerId} not found");

        // 2. Delegate to domain — all business rules live in PlaceOrder()
        var order = customer.PlaceOrder(cmd.Items, pricingService);

        // 3. Persist
        await orderRepo.AddAsync(order, ct);
        await uow.SaveChangesAsync(ct);

        // 4. Return minimal result
        return order.Id.Value;
    }
}

// Domain model owns the business logic
public class Customer : AggregateRoot
{
    public Order PlaceOrder(IReadOnlyList<OrderItemDto> items, IPricingService pricing)
    {
        if (!IsActive) throw new DomainException("Cannot place order for inactive customer");
        if (items.Count == 0) throw new DomainException("Order must have at least one item");

        var order = Order.Create(Id, items, pricing.CalculateTotal(items, this));
        AddDomainEvent(new OrderPlacedEvent(order.Id, Id));
        return order;
    }
}
```

**Why it matters:**

Business logic in handlers cannot be unit tested without the full DI container (repositories, database, etc.). Logic in the domain model is tested in isolation with plain objects and no infrastructure. Handlers with business logic also violate the single responsibility principle and resist reuse — the same rule must be duplicated if needed from a different entry point (background job, event handler).

**Guidelines:**
- Handler = load + delegate + persist + return. Nothing more.
- If you find yourself writing `if/else` business rules in a handler, move them to the domain
- Domain services (not handlers) handle cross-aggregate business operations
- Handlers should be so thin that they barely need unit tests — integration tests cover them sufficiently
- Use `?? throw new NotFoundException(...)` in handlers for missing entities — domain shouldn't know about HTTP concepts

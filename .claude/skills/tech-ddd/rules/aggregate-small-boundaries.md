---
title: Keep Aggregate Boundaries Small
impact: HIGH
tags: [aggregate, consistency, performance, design, ddd]
---

## Keep Aggregate Boundaries Small

Design small aggregates that own only what they need for invariant enforcement. Reference other aggregates by ID (not by object), and avoid loading large object graphs. Large aggregates cause concurrency conflicts, slow queries, and blurry invariant ownership.

**Incorrect (overly large aggregate):**

```csharp
// God aggregate that owns too much
public class Order
{
    public Guid Id { get; private set; }
    public Customer Customer { get; private set; } // full Customer object — wrong!
    public Address ShippingAddress { get; private set; }
    public List<OrderItem> Items { get; private set; }
    public Inventory Inventory { get; private set; } // separate aggregate — wrong!
    public Invoice Invoice { get; private set; }     // separate aggregate — wrong!
    public List<Payment> Payments { get; private set; }
}
// Loading an Order loads the entire Customer, all Inventory, Invoice, and Payments
// Any concurrent modification to Customer/Inventory locks the Order aggregate
```

**Correct (small aggregate with ID references):**

```csharp
// Order aggregate — owns only what it needs for its invariants
public class Order
{
    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }      // ID reference, not object
    public Guid ShippingAddressId { get; private set; } // ID reference
    private readonly List<OrderItem> _items = [];
    public IReadOnlyList<OrderItem> Items => _items.AsReadOnly();
    public OrderStatus Status { get; private set; }
    public Money Total { get; private set; }

    // Order's invariant: items must be non-empty, total must match items
    public void AddItem(Guid productId, int quantity, Money unitPrice)
    {
        if (Status != OrderStatus.Draft)
            throw new DomainException("Cannot modify a confirmed order");
        _items.Add(new OrderItem(productId, quantity, unitPrice));
        Total = _items.Aggregate(Money.Zero, (sum, i) => sum.Add(i.Subtotal));
    }
}

// Separate aggregates
public class Customer { public Guid Id { get; private set; } /* ... */ }
public class Inventory { public Guid ProductId { get; private set; } /* ... */ }
// Updated via domain events: OrderPlacedEvent → InventoryReservationHandler
```

**Why it matters:**

Large aggregates loaded as single units cause: pessimistic locking conflicts (concurrent requests both need the aggregate), slow queries from massive JOINs, and blurry ownership (whose invariant is this?). Small aggregates with ID references are loaded independently, lock independently, and make boundaries explicit.

**Guidelines:**
- Ask: "What must be consistent within a single transaction?" — that defines the boundary
- If two entities rarely need to be modified together in one transaction, they're different aggregates
- Cross-aggregate changes happen via domain events and eventual consistency, not direct references
- An aggregate should typically load in a single database query without more than 1-2 JOINs
- Prefer eventual consistency over distributed transactions between aggregates

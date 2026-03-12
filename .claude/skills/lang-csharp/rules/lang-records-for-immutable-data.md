---
title: Use Records for Immutable Data
impact: HIGH
tags: [records, immutability, dtos, value-objects, csharp]
---

## Use Records for Immutable Data

Use `record` types (or `record struct` for small value types) for DTOs, API request/response models, and value objects. Records provide value equality, immutability by default via positional syntax, and concise declaration with `with` expressions for non-destructive mutation.

**Incorrect (mutable class used as DTO):**

```csharp
// Mutable — anyone can change it after construction
public class CreateOrderRequest
{
    public Guid CustomerId { get; set; }
    public List<OrderItemDto> Items { get; set; }
    public string? DiscountCode { get; set; }
}

// Equality is reference-based — two identical requests are not equal
var a = new CreateOrderRequest { CustomerId = id };
var b = new CreateOrderRequest { CustomerId = id };
Console.WriteLine(a == b); // False
```

**Correct (immutable record):**

```csharp
// Immutable by default with positional syntax
public record CreateOrderRequest(
    Guid CustomerId,
    IReadOnlyList<OrderItemDto> Items,
    string? DiscountCode = null);

public record OrderItemDto(Guid ProductId, int Quantity, decimal UnitPrice);

// Value equality built in
var a = new CreateOrderRequest(id, items);
var b = new CreateOrderRequest(id, items);
Console.WriteLine(a == b); // True

// Non-destructive mutation with 'with'
var updated = request with { DiscountCode = "SAVE10" };
```

**Why it matters:**

Mutable DTOs cause subtle bugs when shared across layers — a service mutates a DTO that a controller still holds a reference to. Records communicate intent (this is data, not behavior), prevent accidental mutation, and give value equality for free, which is essential for testing and caching.

**Guidelines:**
- Use positional `record` syntax for types with few properties
- Use `record class` with `init`-only properties when you need XML serialization compatibility
- Use `record struct` for small value types (2-3 properties) on hot paths to avoid heap allocation
- Prefer `IReadOnlyList<T>` over `List<T>` in record properties to prevent external mutation of collections
- Use `with` expressions for creating modified copies rather than adding mutation methods

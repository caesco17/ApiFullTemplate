---
title: Implement Value Objects as Records
impact: HIGH
tags: [value-objects, records, immutability, equality, ddd]
---

## Implement Value Objects as Records

Implement value objects as C# `record` types (or `record struct` for small, frequently created types). Records provide value equality, immutability, and `with` expressions for non-destructive mutation — exactly the semantics value objects require.

**Incorrect (mutable class with manual equality):**

```csharp
// Manual Equals/GetHashCode — boilerplate, error-prone
public class Money
{
    public decimal Amount { get; set; } // mutable!
    public string Currency { get; set; }

    public override bool Equals(object? obj)
        => obj is Money other && Amount == other.Amount && Currency == other.Currency;

    public override int GetHashCode() => HashCode.Combine(Amount, Currency);
}

var price = new Money { Amount = 10.00m, Currency = "USD" };
price.Amount = 20.00m; // silently mutated — value object must be immutable
```

**Correct (record with domain behavior):**

```csharp
public record Money(decimal Amount, Currency Currency)
{
    // Validate at construction — invalid Money cannot exist
    public Money : this(Amount, Currency)
    {
        if (Amount < 0) throw new DomainException("Money amount cannot be negative");
    }

    public Money Add(Money other)
    {
        if (Currency != other.Currency)
            throw new DomainException($"Cannot add {Currency} and {other.Currency}");
        return this with { Amount = Amount + other.Amount };
    }

    public Money Multiply(decimal factor) => this with { Amount = Amount * factor };

    public static Money Zero(Currency currency) => new(0, currency);
    public override string ToString() => $"{Amount:F2} {Currency}";
}

public record Currency(string Code)
{
    public static readonly Currency USD = new("USD");
    public static readonly Currency EUR = new("EUR");
}

// Value equality is built in
var a = new Money(10.00m, Currency.USD);
var b = new Money(10.00m, Currency.USD);
Console.WriteLine(a == b); // True — value equality
```

**Why it matters:**

Primitive obsession (using `decimal` for money, `string` for email) loses domain meaning and allows invalid states. A `Money` value object can't be negative at construction. Its equality is value-based, not reference-based. Records make this idiomatic in C# with zero boilerplate.

**Guidelines:**
- Validate invariants in the record's positional constructor using constructor chaining (`: this(...)`)
- Use `record struct` for small, hot-path value objects (e.g., `OrderId`, `CustomerId`) to avoid heap allocation
- Configure EF Core owned entity types for value objects: `builder.OwnsOne(o => o.Price)`
- Expose domain operations as methods on the record, not on external classes
- Use strongly-typed IDs as value objects: `public record OrderId(Guid Value);` — prevents passing wrong IDs

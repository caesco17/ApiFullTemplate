---
title: Prefer Pattern Matching Over Type Casting
impact: HIGH
tags: [pattern-matching, switch, type-checking, csharp]
---

## Prefer Pattern Matching Over Type Casting

Use switch expressions, type patterns (`is Type x`), property patterns, and list patterns instead of if/else chains with explicit casts. Pattern matching is exhaustiveness-checked by the compiler when used with switch expressions and discriminated union types.

**Incorrect (if/else with casts):**

```csharp
public string DescribePayment(Payment payment)
{
    if (payment is CreditCardPayment)
    {
        var cc = (CreditCardPayment)payment; // redundant cast
        return $"Card ending in {cc.LastFour}";
    }
    else if (payment is BankTransferPayment)
    {
        var bt = (BankTransferPayment)payment;
        return $"Transfer from {bt.AccountNumber}";
    }
    else
    {
        return "Unknown payment method";
    }
}
```

**Correct (switch expression with type patterns):**

```csharp
public string DescribePayment(Payment payment) => payment switch
{
    CreditCardPayment { LastFour: var last } => $"Card ending in {last}",
    BankTransferPayment { AccountNumber: var acct } => $"Transfer from {acct}",
    CashPayment => "Cash payment",
    _ => throw new ArgumentOutOfRangeException(nameof(payment), "Unknown payment type")
};

// Property pattern for null-safe navigation
public bool IsHighValueOrder(Order? order) =>
    order is { Total.Amount: > 1000, Status: OrderStatus.Confirmed };

// List pattern for sequence matching
public string ClassifyItems(List<OrderItem> items) => items switch
{
    [] => "Empty order",
    [var single] => $"Single item: {single.Name}",
    [_, _, ..] => $"Multiple items ({items.Count})"
};
```

**Why it matters:**

Explicit casts after type checks are redundant and can fail if another developer inserts code between the check and the cast. Switch expressions are exhaustiveness-checked — the compiler warns when a new subtype is added but the switch is not updated. Pattern matching is also more readable: the structure of the code mirrors the structure of the data.

**Guidelines:**
- Use switch expressions (`=>`) over switch statements for returning values
- Use property patterns `{ Property: value }` to match on nested state without intermediate variables
- Use the discard `_` arm as an explicit catch-all in switch expressions — make exhaustiveness intentional
- Use `is` patterns for one-off type checks: `if (result is ErrorResult { Code: 404 } err)`
- Use list patterns for processing known-length sequences

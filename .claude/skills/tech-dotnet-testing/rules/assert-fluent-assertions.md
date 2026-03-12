---
title: Use FluentAssertions for All Assertions
impact: MEDIUM
tags: [assertions, fluent-assertions, readability, xunit, dotnet]
---

## Use FluentAssertions for All Assertions

Use FluentAssertions (`.Should().Be()`, `.Should().BeEquivalentTo()`, `.Should().ThrowAsync<T>()`) instead of xUnit's `Assert` class. FluentAssertions produces descriptive failure messages and supports complex object comparisons with configurable equivalency.

**Incorrect (xUnit Assert — minimal failure messages):**

```csharp
[Fact]
public async Task PlaceOrder_ReturnsCorrectOrderId()
{
    var result = await _handler.Handle(command, CancellationToken.None);

    Assert.NotEqual(Guid.Empty, result); // failure: "Assert.NotEqual() Failure"
    Assert.Equal(expectedTotal, order.Total.Amount); // "Expected: 50.00 Actual: 45.00"
    // No context about why, or what the values represent
}

[Fact]
public async Task PlaceOrder_WithInvalidCustomer_Throws()
{
    // Assert.ThrowsAsync doesn't support async lambdas well
    await Assert.ThrowsAsync<DomainException>(
        () => _handler.Handle(command, CancellationToken.None));
    // No way to assert exception message without extra code
}
```

**Correct (FluentAssertions — readable, self-diagnosing):**

```csharp
[Fact]
public async Task PlaceOrder_WithValidRequest_ReturnsNonEmptyId()
{
    var result = await _handler.Handle(command, CancellationToken.None);

    result.Should().NotBeEmpty(because: "a placed order must receive a new ID");
}

[Fact]
public async Task PlaceOrder_CreatesOrderWithCorrectTotal()
{
    // BeEquivalentTo compares all properties with full diff on failure
    var order = await GetOrderAsync(orderId);
    order.Should().BeEquivalentTo(new
    {
        CustomerId = customerId,
        Total = new { Amount = 50.00m, Currency = "USD" },
        Status = OrderStatus.Pending,
        Items = new[] { new { Quantity = 2, UnitPrice = 25.00m } }
    }, options => options.ExcludingMissingMembers());
}

[Fact]
public async Task PlaceOrder_WithInactiveCustomer_ThrowsDomainException()
{
    var act = () => _handler.Handle(command, CancellationToken.None);

    await act.Should()
        .ThrowAsync<DomainException>()
        .WithMessage("*inactive*")
        .Where(ex => ex.ErrorCode == DomainErrorCodes.CustomerInactive);
}

[Fact]
public async Task GetOrders_ReturnsSortedByDate()
{
    var orders = await _handler.Handle(query, CancellationToken.None);

    orders.Should().HaveCount(3)
        .And.BeInDescendingOrder(o => o.CreatedAt)
        .And.AllSatisfy(o => o.Status.Should().NotBe(OrderStatus.Cancelled));
}
```

**Why it matters:**

xUnit's `Assert.Equal(expected, actual)` on failure produces "Expected: X, Actual: Y" with no context. FluentAssertions failure messages include the `because` clause, show full object diffs for complex types (instead of just `!=`), and make collection failures show which item failed and why. This reduces average time-to-diagnosis for failing tests.

**Guidelines:**
- Use `.Should().BeEquivalentTo()` for comparing DTOs and complex objects — it shows a property-by-property diff on failure
- Use `.Should().ThrowAsync<TException>().WithMessage("*partial*")` for exception testing with wildcard matching
- Use `because: "reason"` on critical assertions to document the intent
- Use `.Should().AllSatisfy(item => item.Property.Should().Be(...))` for collection element assertions
- Import `using FluentAssertions;` — all assertion methods are extension methods on the subject

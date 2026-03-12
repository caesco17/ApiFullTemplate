---
title: Name Tests Using MethodName_Scenario_ExpectedResult
impact: HIGH
tags: [xunit, naming, conventions, readability, dotnet]
---

## Name Tests Using MethodName_Scenario_ExpectedResult

Name test methods as `MethodName_Scenario_ExpectedResult` or `Should_ExpectedBehavior_When_Condition`. Use `[Fact]` for single-case tests, `[Theory]` with `[InlineData]` or `[MemberData]` for parameterized tests.

**Incorrect (unclear test names):**

```csharp
public class OrderTests
{
    [Fact]
    public async Task Test1() { /* ... */ }

    [Fact]
    public async Task OrderTest() { /* ... */ }

    [Fact]
    public async Task TestPlaceOrderHappyPath() { /* ... */ }

    [Fact]
    public async Task PlaceOrderFails() { /* ... */ }
    // What scenario? What failure? Unknown without reading the test body.
}
```

**Correct (self-documenting test names):**

```csharp
public class PlaceOrderHandlerTests
{
    [Fact]
    public async Task Handle_WithValidCustomerAndItems_ReturnsNewOrderId()
    { /* ... */ }

    [Fact]
    public async Task Handle_WithInactiveCustomer_ThrowsDomainException()
    { /* ... */ }

    [Fact]
    public async Task Handle_WithEmptyItemsList_ThrowsDomainException()
    { /* ... */ }

    [Fact]
    public async Task Handle_WithNonExistentCustomer_ThrowsNotFoundException()
    { /* ... */ }

    // Theory for multiple related scenarios
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100)]
    public async Task Handle_WithNonPositiveQuantity_ThrowsValidationException(int quantity)
    { /* ... */ }

    // MemberData for complex inputs
    public static IEnumerable<object[]> InvalidOrderItems =>
    [
        [new OrderItemDto(Guid.Empty, 1, 10.00m), "ProductId is required"],
        [new OrderItemDto(Guid.NewGuid(), 0, 10.00m), "Quantity must be positive"],
        [new OrderItemDto(Guid.NewGuid(), 1, 0m), "Unit price must be positive"],
    ];

    [Theory]
    [MemberData(nameof(InvalidOrderItems))]
    public async Task Handle_WithInvalidItem_ThrowsValidationException(
        OrderItemDto item, string expectedError)
    { /* ... */ }
}
```

**Why it matters:**

When a test fails in CI, the test name is the first thing visible in the failure report — before the stack trace or assertion message. A name like `Handle_WithInactiveCustomer_ThrowsDomainException` immediately tells you what's broken. A name like `TestPlaceOrderFails` requires opening the test file to understand.

**Guidelines:**
- Method name: the public method or scenario being tested (e.g., `Handle`, `PlaceOrder`, `GetOrderById`)
- Scenario: the input or state condition (e.g., `WithValidCustomer`, `WhenCustomerIsInactive`, `WithEmptyItems`)
- Expected result: what should happen (e.g., `ReturnsOrderId`, `ThrowsDomainException`, `Returns404`)
- Use `[Theory]` + `[InlineData]` for boundary value tests (0, 1, max, negative)
- Use `[MemberData]` for complex scenarios with objects or expected error messages
- Test class name mirrors the class under test: `PlaceOrderHandlerTests`, `OrderTests`, `MoneyTests`

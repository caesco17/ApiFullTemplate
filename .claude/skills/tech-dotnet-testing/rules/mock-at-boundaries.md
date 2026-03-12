---
title: Mock Only at Architectural Boundaries
impact: HIGH
tags: [mocking, nsubstitute, boundaries, unit-tests, dotnet]
---

## Mock Only at Architectural Boundaries

Substitute only interfaces that represent external dependencies: repositories, HTTP clients, messaging, email services. Never mock domain classes, value objects, records, or internal collaborators. Use real domain objects in tests.

**Incorrect (mocking domain internals):**

```csharp
[Fact]
public async Task Handle_PlaceOrder_ShouldAddToRepository()
{
    // Mocking domain class — breaks encapsulation and makes test meaningless
    var mockOrder = Substitute.For<Order>(); // wrong
    mockOrder.Id.Returns(Guid.NewGuid());

    // Mocking something that should be a real object
    var mockCustomer = Substitute.For<Customer>(); // wrong
    mockCustomer.PlaceOrder(Arg.Any<List<OrderItemDto>>(), Arg.Any<IPricingService>())
                .Returns(mockOrder);

    var handler = new PlaceOrderHandler(_repo, _uow);
    var result = await handler.Handle(new PlaceOrderCommand(...), CancellationToken.None);
    // Test proves nothing about real domain behavior
}
```

**Correct (mock infrastructure boundaries, use real domain objects):**

```csharp
public class PlaceOrderHandlerTests
{
    private readonly IOrderRepository _repo = Substitute.For<IOrderRepository>();
    private readonly ICustomerRepository _customerRepo = Substitute.For<ICustomerRepository>();
    private readonly IUnitOfWork _uow = Substitute.For<IUnitOfWork>();

    [Fact]
    public async Task Handle_WithValidCustomer_CreatesOrderAndReturnsId()
    {
        // Arrange — real domain objects
        var customerId = Guid.NewGuid();
        var customer = Customer.Create(customerId, "Acme Corp"); // real domain object
        var items = new List<OrderItemDto>
        {
            new(ProductId: Guid.NewGuid(), Quantity: 2, UnitPrice: 25.00m)
        };

        // Mock only the repository boundary
        _customerRepo.GetByIdAsync(Arg.Any<CustomerId>(), Arg.Any<CancellationToken>())
                     .Returns(customer);
        _repo.AddAsync(Arg.Any<Order>(), Arg.Any<CancellationToken>())
             .Returns(Task.CompletedTask);

        var handler = new PlaceOrderHandler(_customerRepo, _repo, _uow);

        // Act
        var orderId = await handler.Handle(
            new PlaceOrderCommand(customerId, items), CancellationToken.None);

        // Assert — verify real domain behavior occurred
        orderId.Should().NotBeEmpty();
        await _repo.Received(1).AddAsync(
            Arg.Is<Order>(o => o.CustomerId == customerId && o.Items.Count == 1),
            Arg.Any<CancellationToken>());
        await _uow.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WithInactiveCustomer_ThrowsDomainException()
    {
        var inactiveCustomer = Customer.Create(Guid.NewGuid(), "Old Corp");
        inactiveCustomer.Deactivate(); // real domain state

        _customerRepo.GetByIdAsync(Arg.Any<CustomerId>(), Arg.Any<CancellationToken>())
                     .Returns(inactiveCustomer);

        var act = () => new PlaceOrderHandler(_customerRepo, _repo, _uow)
            .Handle(new PlaceOrderCommand(...), CancellationToken.None);

        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("*inactive*");
    }
}
```

**Why it matters:**

Mocking domain classes creates meaningless tests — you're testing that your mock returns what you configured, not that your domain logic is correct. Mocking boundaries (infrastructure interfaces) isolates the unit under test from real databases and external systems while exercising real business logic.

**Guidelines:**
- Mock: `IOrderRepository`, `IEmailService`, `IHttpClientFactory`, `IMessageBus`, `IClock`
- Never mock: `Order`, `Customer`, `Money`, domain events, value objects, records
- Use `NSubstitute.Received(n)` to verify method calls with specific arguments
- Use `Arg.Is<T>(predicate)` for flexible argument matching without over-specifying
- Use `Returns(Task.CompletedTask)` for void async methods, `Returns(value)` for value-returning ones

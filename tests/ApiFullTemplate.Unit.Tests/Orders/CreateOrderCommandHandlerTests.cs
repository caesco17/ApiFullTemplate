using ApiFullTemplate.Application.Orders.Commands.CreateOrder;
using ApiFullTemplate.Domain.Orders;
using ApiFullTemplate.Domain.Orders.Repositories;
using FluentAssertions;
using NSubstitute;
using Xunit;

namespace ApiFullTemplate.Unit.Tests.Orders;

public sealed class CreateOrderCommandHandlerTests
{
    private readonly IOrderRepository _repository = Substitute.For<IOrderRepository>();
    private readonly CreateOrderCommandHandler _sut;

    public CreateOrderCommandHandlerTests()
        => _sut = new CreateOrderCommandHandler(_repository);

    [Fact]
    public async Task Handle_ValidCommand_CreatesOrderAndReturnsResponse()
    {
        // Arrange
        var command = new CreateOrderCommand(
            CustomerName: "John Doe",
            CustomerEmail: "john@example.com",
            Items: [new OrderItemRequest("Widget A", 2, 9.99m)]);

        // Act
        var response = await _sut.Handle(command, CancellationToken.None);

        // Assert
        response.OrderId.Should().NotBeEmpty();
        response.Status.Should().Be(OrderStatus.Pending.ToString());
        response.TotalAmount.Should().Be(2 * 9.99m);

        await _repository.Received(1).AddAsync(
            Arg.Is<Order>(o =>
                o.CustomerName == "John Doe" &&
                o.CustomerEmail == "john@example.com" &&
                o.Items.Count == 1),
            Arg.Any<CancellationToken>());

        await _repository.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_MultipleItems_CalculatesTotalCorrectly()
    {
        // Arrange
        var command = new CreateOrderCommand(
            CustomerName: "Jane Doe",
            CustomerEmail: "jane@example.com",
            Items:
            [
                new OrderItemRequest("Widget A", 2, 10.00m),
                new OrderItemRequest("Widget B", 3, 5.00m),
            ]);

        // Act
        var response = await _sut.Handle(command, CancellationToken.None);

        // Assert
        response.TotalAmount.Should().Be(35.00m);
    }
}

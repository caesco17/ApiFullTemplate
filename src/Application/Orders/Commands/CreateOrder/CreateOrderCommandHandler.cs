using ApiFullTemplate.Domain.Orders;
using ApiFullTemplate.Domain.Orders.Repositories;
using MediatR;

namespace ApiFullTemplate.Application.Orders.Commands.CreateOrder;

public sealed class CreateOrderCommandHandler
    : IRequestHandler<CreateOrderCommand, CreateOrderResponse>
{
    private readonly IOrderRepository _orderRepository;

    public CreateOrderCommandHandler(IOrderRepository orderRepository)
        => _orderRepository = orderRepository;

    public async Task<CreateOrderResponse> Handle(
        CreateOrderCommand request,
        CancellationToken cancellationToken)
    {
        var order = Order.Create(
            request.CustomerName,
            request.CustomerEmail);

        foreach (var item in request.Items)
            order.AddItem(item.ProductName, item.Quantity, item.UnitPrice);

        await _orderRepository.AddAsync(order, cancellationToken);
        await _orderRepository.SaveChangesAsync(cancellationToken);

        return new CreateOrderResponse(
            order.Id,
            order.Status.ToString(),
            order.TotalAmount);
    }
}

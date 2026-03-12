using MediatR;

namespace ApiFullTemplate.Application.Orders.Commands.CreateOrder;

public sealed record CreateOrderCommand(
    string CustomerName,
    string CustomerEmail,
    IReadOnlyList<OrderItemRequest> Items
) : IRequest<CreateOrderResponse>;

public sealed record OrderItemRequest(
    string ProductName,
    int Quantity,
    decimal UnitPrice
);

public sealed record CreateOrderResponse(
    Guid OrderId,
    string Status,
    decimal TotalAmount
);

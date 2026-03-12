using MediatR;

namespace ApiFullTemplate.Application.Orders.Queries.GetOrders;

public sealed record GetOrdersQuery(
    int Page = 1,
    int PageSize = 20
) : IRequest<IReadOnlyList<OrderSummaryDto>>;

public sealed record OrderSummaryDto(
    Guid Id,
    string CustomerName,
    string Status,
    decimal TotalAmount,
    DateTime CreatedAt
);

using ApiFullTemplate.Domain.Orders.Repositories;
using MediatR;

namespace ApiFullTemplate.Application.Orders.Queries.GetOrders;

public sealed class GetOrdersQueryHandler
    : IRequestHandler<GetOrdersQuery, IReadOnlyList<OrderSummaryDto>>
{
    private readonly IOrderRepository _orderRepository;

    public GetOrdersQueryHandler(IOrderRepository orderRepository)
        => _orderRepository = orderRepository;

    public async Task<IReadOnlyList<OrderSummaryDto>> Handle(
        GetOrdersQuery request,
        CancellationToken cancellationToken)
    {
        var orders = await _orderRepository.GetPagedAsync(
            request.Page,
            request.PageSize,
            cancellationToken);

        return orders.Select(o => new OrderSummaryDto(
            o.Id,
            o.CustomerName,
            o.Status.ToString(),
            o.TotalAmount,
            o.CreatedAt)).ToList();
    }
}

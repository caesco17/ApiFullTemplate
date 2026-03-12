using ApiFullTemplate.Domain.Common;

namespace ApiFullTemplate.Domain.Orders.Events;

public sealed record OrderCreatedEvent(
    Guid OrderId,
    string CustomerEmail
) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

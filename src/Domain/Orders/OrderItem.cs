using ApiFullTemplate.Domain.Common;

namespace ApiFullTemplate.Domain.Orders;

public sealed class OrderItem : Entity
{
    public Guid OrderId { get; private set; }
    public string ProductName { get; private set; } = string.Empty;
    public int Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal LineTotal => Quantity * UnitPrice;

    private OrderItem() { }  // EF Core

    internal static OrderItem Create(Guid orderId, string productName, int quantity, decimal unitPrice)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(productName);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        if (unitPrice <= 0) throw new ArgumentOutOfRangeException(nameof(unitPrice));

        return new OrderItem
        {
            OrderId = orderId,
            ProductName = productName,
            Quantity = quantity,
            UnitPrice = unitPrice,
        };
    }
}

namespace ApacTest.Domain.Entities;

public class OrderItem
{
    public Guid Id { get; private set; }
    public Guid OrderId { get; private set; }
    public Order Order { get; private set; } = default!;
    public Guid MenuItemId { get; private set; }
    public string MenuItemName { get; private set; } = default!;
    public decimal UnitPrice { get; private set; }
    public int Quantity { get; private set; }

    private OrderItem() { }

    public OrderItem(Guid id, Guid orderId, Guid menuItemId,
        string menuItemName, decimal unitPrice, int quantity)
    {
        Id = id;
        OrderId = orderId;
        MenuItemId = menuItemId;
        MenuItemName = menuItemName;
        UnitPrice = unitPrice;
        Quantity = quantity;
    }
}
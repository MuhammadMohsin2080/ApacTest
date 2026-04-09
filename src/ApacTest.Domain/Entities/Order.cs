using ApacTest.Domain.Enums;

namespace ApacTest.Domain.Entities;

public class Order
{
    public Guid Id { get; private set; }
    public Guid ParentId { get; private set; }
    public Parent Parent { get; private set; } = default!;
    public Guid StudentId { get; private set; }
    public Student Student { get; private set; } = default!;
    public Guid CanteenId { get; private set; }
    public Canteen Canteen { get; private set; } = default!;
    public DateOnly FulfilmentDate { get; private set; }
    public OrderStatus Status { get; private set; }
    public decimal TotalAmount { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public string? IdempotencyKey { get; private set; }

    private readonly List<OrderItem> _items = new();
    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

    private Order() { }

    public Order(Guid id, Guid parentId, Guid studentId, Guid canteenId,
        DateOnly fulfilmentDate, string? idempotencyKey = null)
    {
        Id = id;
        ParentId = parentId;
        StudentId = studentId;
        CanteenId = canteenId;
        FulfilmentDate = fulfilmentDate;
        Status = OrderStatus.Confirmed;
        CreatedAtUtc = DateTime.UtcNow;
        IdempotencyKey = idempotencyKey;
    }

    public void AddItem(Guid menuItemId, string menuItemName, decimal unitPrice, int quantity)
    {
        _items.Add(new OrderItem(Guid.NewGuid(), Id, menuItemId, menuItemName, unitPrice, quantity));
        RecalculateTotal();
    }

    public void Cancel()
    {
        if (Status != OrderStatus.Confirmed)
            throw new Exceptions.DomainException("Only confirmed orders can be cancelled.");
        Status = OrderStatus.Cancelled;
    }

    public void Fulfil()
    {
        if (Status != OrderStatus.Confirmed)
            throw new Exceptions.DomainException("Only confirmed orders can be fulfilled.");
        Status = OrderStatus.Fulfilled;
    }

    private void RecalculateTotal()
    {
        TotalAmount = _items.Sum(i => i.UnitPrice * i.Quantity);
    }
}
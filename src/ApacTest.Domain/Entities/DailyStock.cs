namespace ApacTest.Domain.Entities;

public class DailyStock
{
    public Guid Id { get; private set; }
    public Guid MenuItemId { get; private set; }
    public MenuItem MenuItem { get; private set; } = default!;
    public DateOnly Date { get; private set; }
    public int QuantitySold { get; private set; }
    public byte[] Version { get; private set; } = default!;

    private DailyStock() { }

    public DailyStock(Guid menuItemId, DateOnly date)
    {
        Id = Guid.NewGuid();
        MenuItemId = menuItemId;
        Date = date;
        QuantitySold = 0;
    }

    public void IncrementSold(int quantity)
    {
        if (quantity <= 0)
            throw new Exceptions.DomainException("Quantity must be positive.");
        QuantitySold += quantity;
    }
}
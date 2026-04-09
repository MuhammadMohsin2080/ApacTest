namespace ApacTest.Domain.Entities;

public class MenuItem
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = default!;
    public decimal Price { get; private set; }
    public int? DailyStockCount { get; private set; }
    public Guid CanteenId { get; private set; }
    public Canteen Canteen { get; private set; } = default!;

    private readonly List<string> _allergenTags = new();
    public IReadOnlyCollection<string> AllergenTags => _allergenTags.AsReadOnly();

    private MenuItem() { }

    public MenuItem(Guid id, string name, decimal price, Guid canteenId,
        int? dailyStockCount = null, IEnumerable<string>? allergenTags = null)
    {
        Id = id;
        Name = name;
        Price = price;
        CanteenId = canteenId;
        DailyStockCount = dailyStockCount;

        if (allergenTags != null)
            _allergenTags.AddRange(allergenTags.Select(a => a.ToLowerInvariant()));
    }

    public bool HasSufficientStock(int requestedQuantity, int alreadySoldToday)
    {
        if (DailyStockCount is null) return true;
        return (DailyStockCount.Value - alreadySoldToday) >= requestedQuantity;
    }

    public void DecrementStock(int quantity)
    {
        if (DailyStockCount is null) return;
        if (DailyStockCount.Value < quantity)
            throw new Exceptions.DomainException($"Insufficient stock for menu item '{Name}'.");
        DailyStockCount -= quantity;
    }
}
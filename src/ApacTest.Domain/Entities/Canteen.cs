namespace ApacTest.Domain.Entities;

public class Canteen
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = default!;

    public string OpeningDays { get; private set; } = default!;

    public TimeOnly CutOffTime { get; private set; }

    private readonly List<MenuItem> _menuItems = new();
    public IReadOnlyCollection<MenuItem> MenuItems => _menuItems.AsReadOnly();

    private Canteen() { }

    public Canteen(Guid id, string name, string openingDays, TimeOnly cutOffTime)
    {
        Id = id;
        Name = name;
        OpeningDays = openingDays;
        CutOffTime = cutOffTime;
    }

    public bool IsOpenOn(DayOfWeek day)
    {
        return OpeningDays
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(d => Enum.TryParse<DayOfWeek>(d, ignoreCase: true, out var parsed) && parsed == day);
    }

    public bool IsPastCutOff(DateTime currentDateTime, DateOnly fulfilmentDate)
    {
        if (DateOnly.FromDateTime(currentDateTime) != fulfilmentDate)
            return false;

        return TimeOnly.FromDateTime(currentDateTime) > CutOffTime;
    }
}
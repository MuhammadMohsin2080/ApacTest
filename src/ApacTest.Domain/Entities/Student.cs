namespace ApacTest.Domain.Entities;

public class Student
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = default!;
    public Guid ParentId { get; private set; }
    public Parent Parent { get; private set; } = default!;

    private readonly List<string> _allergens = new();
    public IReadOnlyCollection<string> Allergens => _allergens.AsReadOnly();

    private Student() { }

    public Student(Guid id, string name, Guid parentId, IEnumerable<string>? allergens = null)
    {
        Id = id;
        Name = name;
        ParentId = parentId;

        if (allergens != null)
            _allergens.AddRange(allergens.Select(a => a.ToLowerInvariant()));
    }

    public bool HasAllergenConflict(IEnumerable<string> menuItemAllergens)
    {
        if (!_allergens.Any()) return false;
        return menuItemAllergens
            .Select(a => a.ToLowerInvariant())
            .Any(a => _allergens.Contains(a));
    }
}
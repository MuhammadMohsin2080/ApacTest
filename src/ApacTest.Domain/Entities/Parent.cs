namespace ApacTest.Domain.Entities;

public class Parent
{
    public Guid Id { get; private set; }
    public string Email { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public decimal WalletBalance { get; private set; }
    public byte[] Version { get; private set; } = default!;

    private readonly List<Student> _students = new();
    public IReadOnlyCollection<Student> Students => _students.AsReadOnly();

    private Parent() { }

    public Parent(Guid id, string email, string name, decimal walletBalance)
    {
        Id = id;
        Email = email;
        Name = name;
        WalletBalance = walletBalance;
    }

    public void DebitWallet(decimal amount)
    {
        if (amount <= 0)
            throw new Exceptions.DomainException("Debit amount must be positive.");

        if (WalletBalance < amount)
            throw new Exceptions.DomainException("Insufficient wallet balance.");

        WalletBalance -= amount;
    }

    public void CreditWallet(decimal amount)
    {
        if (amount <= 0)
            throw new Exceptions.DomainException("Credit amount must be positive.");

        WalletBalance += amount;
    }

    public bool HasSufficientBalance(decimal amount) => WalletBalance >= amount;
}
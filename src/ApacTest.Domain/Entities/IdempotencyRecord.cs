namespace ApacTest.Domain.Entities;

public class IdempotencyRecord
{
    public Guid Id { get; private set; }
    public string Key { get; private set; } = default!;
    public Guid OrderId { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime ExpiresAtUtc { get; private set; }

    private IdempotencyRecord() { }

    public IdempotencyRecord(string key, Guid orderId)
    {
        Id = Guid.NewGuid();
        Key = key;
        OrderId = orderId;
        CreatedAtUtc = DateTime.UtcNow;
        ExpiresAtUtc = DateTime.UtcNow.AddHours(24);
    }

    public bool IsExpired() => DateTime.UtcNow > ExpiresAtUtc;
}
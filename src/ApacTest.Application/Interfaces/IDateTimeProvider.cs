namespace ApacTest.Application.Interfaces;

public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
}
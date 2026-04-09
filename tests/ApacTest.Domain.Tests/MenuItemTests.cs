using ApacTest.Domain.Entities;
using ApacTest.Domain.Exceptions;
using FluentAssertions;

namespace ApacTest.Domain.Tests;

[TestFixture]
public class MenuItemTests
{
    [Test]
    public void HasSufficientStock_WhenUnlimitedStock_ShouldReturnTrue()
    {
        var item = new MenuItem(Guid.NewGuid(), "Fruit", 3m, Guid.NewGuid());

        item.HasSufficientStock(100, 0).Should().BeTrue();
    }

    [Test]
    public void HasSufficientStock_WhenEnoughRemaining_ShouldReturnTrue()
    {
        var item = new MenuItem(Guid.NewGuid(), "Sandwich", 5m, Guid.NewGuid(), dailyStockCount: 50);

        item.HasSufficientStock(10, 30).Should().BeTrue();
    }

    [Test]
    public void HasSufficientStock_WhenNotEnough_ShouldReturnFalse()
    {
        var item = new MenuItem(Guid.NewGuid(), "Sandwich", 5m, Guid.NewGuid(), dailyStockCount: 50);

        item.HasSufficientStock(25, 30).Should().BeFalse();
    }

    [Test]
    public void HasSufficientStock_ExactlyEnough_ShouldReturnTrue()
    {
        var item = new MenuItem(Guid.NewGuid(), "Sandwich", 5m, Guid.NewGuid(), dailyStockCount: 50);

        item.HasSufficientStock(20, 30).Should().BeTrue();
    }
}

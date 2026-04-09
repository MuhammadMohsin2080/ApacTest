using ApacTest.Domain.Entities;
using FluentAssertions;

namespace ApacTest.Domain.Tests;

[TestFixture]
public class CanteenTests
{
    [Test]
    public void IsOpenOn_WhenDayIsInOpeningDays_ShouldReturnTrue()
    {
        var canteen = new Canteen(Guid.NewGuid(), "Test Canteen", "Monday,Tuesday,Wednesday", new TimeOnly(22, 30));

        canteen.IsOpenOn(DayOfWeek.Monday).Should().BeTrue();
        canteen.IsOpenOn(DayOfWeek.Wednesday).Should().BeTrue();
    }

    [Test]
    public void IsOpenOn_WhenDayIsNotInOpeningDays_ShouldReturnFalse()
    {
        var canteen = new Canteen(Guid.NewGuid(), "Test Canteen", "Monday,Tuesday,Wednesday", new TimeOnly(22, 30));

        canteen.IsOpenOn(DayOfWeek.Saturday).Should().BeFalse();
        canteen.IsOpenOn(DayOfWeek.Sunday).Should().BeFalse();
    }

    [Test]
    public void IsPastCutOff_WhenBeforeCutOff_ShouldReturnFalse()
    {
        var canteen = new Canteen(Guid.NewGuid(), "Test Canteen", "Monday", new TimeOnly(22, 30));
        var now = new DateTime(2026, 4, 6, 9, 0, 0); // 9:00 AM Monday
        var fulfilmentDate = new DateOnly(2026, 4, 6);

        canteen.IsPastCutOff(now, fulfilmentDate).Should().BeFalse();
    }

    [Test]
    public void IsPastCutOff_WhenAfterCutOff_ShouldReturnTrue()
    {
        var canteen = new Canteen(Guid.NewGuid(), "Test Canteen", "Monday", new TimeOnly(9, 30));
        var now = new DateTime(2026, 4, 6, 10, 0, 0); // 10:00 AM Monday
        var fulfilmentDate = new DateOnly(2026, 4, 6);

        canteen.IsPastCutOff(now, fulfilmentDate).Should().BeTrue();
    }

    [Test]
    public void IsPastCutOff_WhenExactlyCutOff_ShouldReturnFalse()
    {
        var canteen = new Canteen(Guid.NewGuid(), "Test Canteen", "Monday", new TimeOnly(22, 30));
        var now = new DateTime(2026, 4, 6, 9, 30, 0);
        var fulfilmentDate = new DateOnly(2026, 4, 6);

        canteen.IsPastCutOff(now, fulfilmentDate).Should().BeFalse();
    }

    [Test]
    public void IsPastCutOff_WhenDifferentDay_ShouldReturnFalse()
    {
        var canteen = new Canteen(Guid.NewGuid(), "Test Canteen", "Monday,Tuesday", new TimeOnly(22, 30));
        var now = new DateTime(2026, 4, 6, 23, 59, 0); // 11:59 PM Monday
        var fulfilmentDate = new DateOnly(2026, 4, 7); // Tuesday

        canteen.IsPastCutOff(now, fulfilmentDate).Should().BeFalse();
    }
}

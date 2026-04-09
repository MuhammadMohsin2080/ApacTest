using ApacTest.Domain.Entities;
using ApacTest.Domain.Exceptions;
using FluentAssertions;

namespace ApacTest.Domain.Tests;

[TestFixture]
public class ParentTests
{
    [Test]
    public void DebitWallet_WithSufficientBalance_ShouldDeductAmount()
    {
        var parent = new Parent(Guid.NewGuid(), "test@test.com", "Test", 100m);

        parent.DebitWallet(30m);

        parent.WalletBalance.Should().Be(70m);
    }

    [Test]
    public void DebitWallet_WithInsufficientBalance_ShouldThrow()
    {
        var parent = new Parent(Guid.NewGuid(), "test@test.com", "Test", 10m);

        var act = () => parent.DebitWallet(50m);

        act.Should().Throw<DomainException>().WithMessage("*Insufficient*");
    }

    [Test]
    public void DebitWallet_WithZeroAmount_ShouldThrow()
    {
        var parent = new Parent(Guid.NewGuid(), "test@test.com", "Test", 100m);

        var act = () => parent.DebitWallet(0m);

        act.Should().Throw<DomainException>().WithMessage("*positive*");
    }

    [Test]
    public void HasSufficientBalance_WhenEnough_ShouldReturnTrue()
    {
        var parent = new Parent(Guid.NewGuid(), "test@test.com", "Test", 50m);

        parent.HasSufficientBalance(50m).Should().BeTrue();
    }

    [Test]
    public void HasSufficientBalance_WhenNotEnough_ShouldReturnFalse()
    {
        var parent = new Parent(Guid.NewGuid(), "test@test.com", "Test", 49.99m);

        parent.HasSufficientBalance(50m).Should().BeFalse();
    }

    [Test]
    public void CreditWallet_ShouldIncreaseBalance()
    {
        var parent = new Parent(Guid.NewGuid(), "test@test.com", "Test", 10m);

        parent.CreditWallet(25m);

        parent.WalletBalance.Should().Be(35m);
    }
}

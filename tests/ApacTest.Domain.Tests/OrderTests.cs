using ApacTest.Domain.Entities;
using ApacTest.Domain.Enums;
using ApacTest.Domain.Exceptions;
using FluentAssertions;

namespace ApacTest.Domain.Tests;

[TestFixture]
public class OrderTests
{
    [Test]
    public void NewOrder_ShouldBeConfirmed()
    {
        var order = new Order(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            DateOnly.FromDateTime(DateTime.Today));

        order.Status.Should().Be(OrderStatus.Confirmed);
    }

    [Test]
    public void AddItem_ShouldRecalculateTotal()
    {
        var order = new Order(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            DateOnly.FromDateTime(DateTime.Today));

        order.AddItem(Guid.NewGuid(), "Item A", 5.50m, 2);
        order.AddItem(Guid.NewGuid(), "Item B", 3.00m, 1);

        order.TotalAmount.Should().Be(14.00m);
        order.Items.Should().HaveCount(2);
    }

    [Test]
    public void Cancel_WhenConfirmed_ShouldSetCancelled()
    {
        var order = new Order(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            DateOnly.FromDateTime(DateTime.Today));

        order.Cancel();

        order.Status.Should().Be(OrderStatus.Cancelled);
    }

    [Test]
    public void Cancel_WhenAlreadyCancelled_ShouldThrow()
    {
        var order = new Order(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            DateOnly.FromDateTime(DateTime.Today));
        order.Cancel();

        var act = () => order.Cancel();

        act.Should().Throw<DomainException>();
    }

    [Test]
    public void Fulfil_WhenConfirmed_ShouldSetFulfilled()
    {
        var order = new Order(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            DateOnly.FromDateTime(DateTime.Today));

        order.Fulfil();

        order.Status.Should().Be(OrderStatus.Fulfilled);
    }

    [Test]
    public void Fulfil_WhenCancelled_ShouldThrow()
    {
        var order = new Order(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            DateOnly.FromDateTime(DateTime.Today));
        order.Cancel();

        var act = () => order.Fulfil();

        act.Should().Throw<DomainException>();
    }
}

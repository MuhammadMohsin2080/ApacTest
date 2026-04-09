using ApacTest.Application.Commands;
using ApacTest.Application.DTOs;
using ApacTest.Application.Validators;
using FluentAssertions;
using FluentValidation.TestHelper;

namespace ApacTest.Application.Tests;

[TestFixture]
public class CreateOrderCommandValidatorTests
{
    private CreateOrderCommandValidator _validator = null!;

    [SetUp]
    public void SetUp()
    {
        _validator = new CreateOrderCommandValidator();
    }

    [Test]
    public void Validate_ValidCommand_ShouldHaveNoErrors()
    {
        var command = new CreateOrderCommand(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            new DateOnly(2026, 4, 6),
            new List<OrderItemDto> { new(Guid.NewGuid(), 2) },
            null);

        var result = _validator.TestValidate(command);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Test]
    public void Validate_EmptyParentId_ShouldHaveError()
    {
        var command = new CreateOrderCommand(
            Guid.Empty, Guid.NewGuid(), Guid.NewGuid(),
            new DateOnly(2026, 4, 6),
            new List<OrderItemDto> { new(Guid.NewGuid(), 1) },
            null);

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.ParentId)
            .WithErrorMessage("ParentId is required.");
    }

    [Test]
    public void Validate_EmptyStudentId_ShouldHaveError()
    {
        var command = new CreateOrderCommand(
            Guid.NewGuid(), Guid.Empty, Guid.NewGuid(),
            new DateOnly(2026, 4, 6),
            new List<OrderItemDto> { new(Guid.NewGuid(), 1) },
            null);

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.StudentId)
            .WithErrorMessage("StudentId is required.");
    }

    [Test]
    public void Validate_EmptyCanteenId_ShouldHaveError()
    {
        var command = new CreateOrderCommand(
            Guid.NewGuid(), Guid.NewGuid(), Guid.Empty,
            new DateOnly(2026, 4, 6),
            new List<OrderItemDto> { new(Guid.NewGuid(), 1) },
            null);

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.CanteenId)
            .WithErrorMessage("CanteenId is required.");
    }

    [Test]
    public void Validate_DefaultFulfilmentDate_ShouldHaveError()
    {
        var command = new CreateOrderCommand(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            default,
            new List<OrderItemDto> { new(Guid.NewGuid(), 1) },
            null);

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.FulfilmentDate)
            .WithErrorMessage("FulfilmentDate is required.");
    }

    [Test]
    public void Validate_EmptyItems_ShouldHaveError()
    {
        var command = new CreateOrderCommand(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            new DateOnly(2026, 4, 6),
            new List<OrderItemDto>(),
            null);

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.Items)
            .WithErrorMessage("At least one item is required.");
    }

    [Test]
    public void Validate_NullItems_ShouldHaveError()
    {
        var command = new CreateOrderCommand(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            new DateOnly(2026, 4, 6),
            null!,
            null);

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.Items);
    }

    [Test]
    public void Validate_ItemWithEmptyMenuItemId_ShouldHaveError()
    {
        var command = new CreateOrderCommand(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            new DateOnly(2026, 4, 6),
            new List<OrderItemDto> { new(Guid.Empty, 1) },
            null);

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor("Items[0].MenuItemId")
            .WithErrorMessage("MenuItemId is required.");
    }

    [Test]
    public void Validate_ItemWithZeroQuantity_ShouldHaveError()
    {
        var command = new CreateOrderCommand(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            new DateOnly(2026, 4, 6),
            new List<OrderItemDto> { new(Guid.NewGuid(), 0) },
            null);

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor("Items[0].Quantity")
            .WithErrorMessage("Quantity must be greater than zero.");
    }

    [Test]
    public void Validate_ItemWithNegativeQuantity_ShouldHaveError()
    {
        var command = new CreateOrderCommand(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            new DateOnly(2026, 4, 6),
            new List<OrderItemDto> { new(Guid.NewGuid(), -1) },
            null);

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor("Items[0].Quantity")
            .WithErrorMessage("Quantity must be greater than zero.");
    }

    [Test]
    public void Validate_MultipleItems_OneInvalid_ShouldHaveErrorForInvalidOnly()
    {
        var command = new CreateOrderCommand(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            new DateOnly(2026, 4, 6),
            new List<OrderItemDto>
            {
                new(Guid.NewGuid(), 2),
                new(Guid.Empty, 0)
            },
            null);

        var result = _validator.TestValidate(command);

        result.ShouldNotHaveValidationErrorFor("Items[0].MenuItemId");
        result.ShouldNotHaveValidationErrorFor("Items[0].Quantity");
        result.ShouldHaveValidationErrorFor("Items[1].MenuItemId");
        result.ShouldHaveValidationErrorFor("Items[1].Quantity");
    }

    [Test]
    public void Validate_MultipleErrors_ShouldReportAll()
    {
        var command = new CreateOrderCommand(
            Guid.Empty, Guid.Empty, Guid.Empty,
            default,
            new List<OrderItemDto>(),
            null);

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.ParentId);
        result.ShouldHaveValidationErrorFor(x => x.StudentId);
        result.ShouldHaveValidationErrorFor(x => x.CanteenId);
        result.ShouldHaveValidationErrorFor(x => x.FulfilmentDate);
        result.ShouldHaveValidationErrorFor(x => x.Items);
    }
}

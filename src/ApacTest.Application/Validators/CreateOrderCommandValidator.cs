using ApacTest.Application.Commands;
using FluentValidation;

namespace ApacTest.Application.Validators;

public class CreateOrderCommandValidator : AbstractValidator<CreateOrderCommand>
{
    public CreateOrderCommandValidator()
    {
        RuleFor(x => x.ParentId).NotEmpty().WithMessage("ParentId is required.");
        RuleFor(x => x.StudentId).NotEmpty().WithMessage("StudentId is required.");
        RuleFor(x => x.CanteenId).NotEmpty().WithMessage("CanteenId is required.");
        RuleFor(x => x.FulfilmentDate).NotEmpty().WithMessage("FulfilmentDate is required.");
        RuleFor(x => x.Items).NotEmpty().WithMessage("At least one item is required.");
        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.MenuItemId).NotEmpty().WithMessage("MenuItemId is required.");
            item.RuleFor(i => i.Quantity).GreaterThan(0).WithMessage("Quantity must be greater than zero.");
        });
    }
}
using ApacTest.Application.Behaviours;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using MediatR;

namespace ApacTest.Application.Tests;

[TestFixture]
public class ValidationBehaviourTests
{
    [Test]
    public async Task Handle_NoValidators_ShouldCallNext()
    {
        var behaviour = new ValidationBehaviour<TestRequest, string>(
            Enumerable.Empty<IValidator<TestRequest>>());
        var called = false;

        var result = await behaviour.Handle(
            new TestRequest(),
            () => { called = true; return Task.FromResult("ok"); },
            CancellationToken.None);

        result.Should().Be("ok");
        called.Should().BeTrue();
    }

    [Test]
    public async Task Handle_ValidRequest_ShouldCallNext()
    {
        var validator = new AlwaysValidValidator();
        var behaviour = new ValidationBehaviour<TestRequest, string>(new[] { validator });

        var result = await behaviour.Handle(
            new TestRequest(),
            () => Task.FromResult("ok"),
            CancellationToken.None);

        result.Should().Be("ok");
    }

    [Test]
    public async Task Handle_InvalidRequest_ShouldThrowValidationException()
    {
        var validator = new AlwaysInvalidValidator();
        var behaviour = new ValidationBehaviour<TestRequest, string>(new[] { validator });

        var act = () => behaviour.Handle(
            new TestRequest(),
            () => Task.FromResult("ok"),
            CancellationToken.None);

        var ex = await act.Should().ThrowAsync<ValidationException>();
        ex.Which.Errors.Should().ContainSingle()
            .Which.ErrorMessage.Should().Be("Test error");
    }

    [Test]
    public async Task Handle_InvalidRequest_ShouldNotCallNext()
    {
        var validator = new AlwaysInvalidValidator();
        var behaviour = new ValidationBehaviour<TestRequest, string>(new[] { validator });
        var called = false;

        var act = () => behaviour.Handle(
            new TestRequest(),
            () => { called = true; return Task.FromResult("ok"); },
            CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
        called.Should().BeFalse();
    }

    [Test]
    public async Task Handle_MultipleValidators_OneInvalid_ShouldThrow()
    {
        var validators = new IValidator<TestRequest>[]
        {
            new AlwaysValidValidator(),
            new AlwaysInvalidValidator()
        };
        var behaviour = new ValidationBehaviour<TestRequest, string>(validators);

        var act = () => behaviour.Handle(
            new TestRequest(),
            () => Task.FromResult("ok"),
            CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Test]
    public async Task Handle_MultipleValidators_AllValid_ShouldCallNext()
    {
        var validators = new IValidator<TestRequest>[]
        {
            new AlwaysValidValidator(),
            new AlwaysValidValidator()
        };
        var behaviour = new ValidationBehaviour<TestRequest, string>(validators);

        var result = await behaviour.Handle(
            new TestRequest(),
            () => Task.FromResult("ok"),
            CancellationToken.None);

        result.Should().Be("ok");
    }

    [Test]
    public async Task Handle_MultipleFailures_ShouldAggregateErrors()
    {
        var validator = new MultiErrorValidator();
        var behaviour = new ValidationBehaviour<TestRequest, string>(new[] { validator });

        var act = () => behaviour.Handle(
            new TestRequest(),
            () => Task.FromResult("ok"),
            CancellationToken.None);

        var ex = await act.Should().ThrowAsync<ValidationException>();
        ex.Which.Errors.Should().HaveCount(2);
    }

    public record TestRequest : IRequest<string>;

    private class AlwaysValidValidator : AbstractValidator<TestRequest>
    {
    }

    private class AlwaysInvalidValidator : AbstractValidator<TestRequest>
    {
        public AlwaysInvalidValidator()
        {
            RuleFor(_ => _).Must(_ => false).WithMessage("Test error");
        }
    }

    private class MultiErrorValidator : AbstractValidator<TestRequest>
    {
        public MultiErrorValidator()
        {
            RuleFor(_ => _).Must(_ => false).WithMessage("Error 1");
            RuleFor(_ => _).Must(_ => false).WithMessage("Error 2");
        }
    }
}

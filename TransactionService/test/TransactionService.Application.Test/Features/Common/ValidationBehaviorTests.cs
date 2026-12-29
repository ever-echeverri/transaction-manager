using FluentAssertions;
using FluentValidation;
using NSubstitute;
using TransactionService.Application.Features.Common;

namespace TransactionService.Application.Test.Features.Common;

public sealed class ValidationBehaviorTests
{
    public sealed record SampleRequest(string Name);

    [Fact]
    public async Task Handle_without_validators_invokes_next()
    {
        // Arrange
        var behavior = new ValidationBehavior<SampleRequest, string>(
            Array.Empty<IValidator<SampleRequest>>()
        );
        var nextInvoked = false;
        Task<string> Next()
        {
            nextInvoked = true;
            return Task.FromResult("ok");
        }

        // Act
        var result = await behavior.Handle(
            new SampleRequest("value"),
            Next,
            CancellationToken.None
        );

        // Asserts callback
        result.Should().Be("ok");
        nextInvoked.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_with_valid_request_invokes_next()
    {
        // Arrange
        var validatorMock = Substitute.For<IValidator<SampleRequest>>();
        validatorMock
            .ValidateAsync(
                Arg.Any<ValidationContext<SampleRequest>>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(new FluentValidation.Results.ValidationResult());
        var behavior = new ValidationBehavior<SampleRequest, string>([validatorMock]);
        var nextInvoked = false;
        Task<string> Next()
        {
            nextInvoked = true;
            return Task.FromResult("ok");
        }

        // Act
        var result = await behavior.Handle(
            new SampleRequest("value"),
            Next,
            CancellationToken.None
        );

        // Asserts Mocks
        await validatorMock
            .Received(1)
            .ValidateAsync(
                Arg.Any<ValidationContext<SampleRequest>>(),
                Arg.Any<CancellationToken>()
            );

        // Asserts callback
        result.Should().Be("ok");
        nextInvoked.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_with_invalid_request_throws_validation_exception_and_does_not_invoke_next()
    {
        // Arrange
        var validatorMock = Substitute.For<IValidator<SampleRequest>>();
        validatorMock
            .ValidateAsync(
                Arg.Any<ValidationContext<SampleRequest>>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(
                new FluentValidation.Results.ValidationResult(
                    [new FluentValidation.Results.ValidationFailure("Name", "Name is required.")]
                )
            );
        var behavior = new ValidationBehavior<SampleRequest, string>([validatorMock]);
        var nextInvoked = false;
        Task<string> Next()
        {
            nextInvoked = true;
            return Task.FromResult("ok");
        }

        // Act
        var exception = await Record.ExceptionAsync(
            () => behavior.Handle(new SampleRequest("value"), Next, CancellationToken.None)
        );

        // Asserts Mocks
        await validatorMock
            .Received(1)
            .ValidateAsync(
                Arg.Any<ValidationContext<SampleRequest>>(),
                Arg.Any<CancellationToken>()
            );

        // Asserts callback
        exception.Should().BeOfType<ValidationException>();
        nextInvoked.Should().BeFalse();
    }
}

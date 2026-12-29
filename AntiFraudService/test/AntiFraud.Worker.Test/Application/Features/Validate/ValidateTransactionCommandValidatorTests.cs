using FluentAssertions;
using AntiFraud.Worker.Application.Features.Validate;
using AntiFraud.Worker.Domain.Entities.Transaction.Enums;
using AntiFraud.Worker.Test.Data.Mothers;

namespace AntiFraud.Worker.Test.Application.Features.Validate;

public sealed class ValidateTransactionCommandValidatorTests
{
    private readonly ValidateTransactionCommandValidator _validator = new();

    private static ValidateTransactionCommand ValidCommand(decimal amount = 1000m) =>
        new()
        {
            TransactionId = FraudAssessmentMother.DefaultTransactionId,
            SourceAccountId = TransactionMother.DefaultSourceAccountId,
            TargetAccountId = TransactionMother.DefaultTargetAccountId,
            TransferType = TransferType.Internal,
            Amount = amount,
            Status = TransactionStatus.Pending,
            OccurredAtUtc = TransactionMother.DefaultOccurredAtUtc,
        };

    [Fact]
    public void Validate_valid_command_has_no_errors()
    {
        // Arrange
        var command = ValidCommand();

        // Act
        var result = _validator.Validate(command);

        // Asserts callback
        result.IsValid.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }

    [Fact]
    public void Validate_invalid_command_reports_domain_messages()
    {
        // Arrange
        var command = new ValidateTransactionCommand
        {
            TransactionId = Guid.Empty,
            SourceAccountId = Guid.Empty,
            TargetAccountId = TransactionMother.DefaultTargetAccountId,
            TransferType = (TransferType)99,
            Amount = 0m,
            Status = (TransactionStatus)99,
            OccurredAtUtc = TransactionMother.DefaultOccurredAtUtc,
        };

        // Act
        var result = _validator.Validate(command);

        // Asserts callback
        result.IsValid.Should().BeFalse();
        result.Errors.Select(error => error.ErrorMessage)
            .Should()
            .Contain(
                [
                    "Transaction ID cannot be empty.",
                    "Source account ID cannot be empty.",
                    "Transaction amount must be greater than zero.",
                    "Transfer type must be Internal, External or Payment.",
                    "Transaction status is not valid.",
                ]
            );
    }
}

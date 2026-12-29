using FluentAssertions;
using TransactionService.Application.Features.Transactions.Create;
using TransactionService.Domain.Entities.Transaction.Enums;

namespace TransactionService.Application.Test.Features.Transactions.Create;

public sealed class CreateTransactionCommandValidatorTests
{
    private readonly CreateTransactionCommandValidator _validator = new();

    [Fact]
    public void Validate_valid_command_has_no_errors()
    {
        // Arrange
        var command = new CreateTransactionCommand
        {
            SourceAccountId = Guid.NewGuid(),
            TargetAccountId = Guid.NewGuid(),
            TransferType = TransferType.Internal,
            Amount = 10m,
        };

        // Act
        var result = _validator.Validate(command);

        // Asserts callback
        result.IsValid.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }

    [Fact]
    public void Validate_empty_accounts_and_non_positive_amount_reports_domain_messages()
    {
        // Arrange
        var command = new CreateTransactionCommand
        {
            SourceAccountId = Guid.Empty,
            TargetAccountId = Guid.Empty,
            TransferType = (TransferType)99,
            Amount = 0m,
        };

        // Act
        var result = _validator.Validate(command);

        // Asserts callback
        result.IsValid.Should().BeFalse();
        result.Errors.Select(error => error.ErrorMessage)
            .Should()
            .Contain(
                [
                    "Source account ID cannot be empty.",
                    "Target account ID cannot be empty.",
                    "Transaction amount must be greater than zero.",
                    "Transfer type must be Internal, External or Payment.",
                ]
            );
    }
}

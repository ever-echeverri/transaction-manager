using FluentAssertions;
using TransactionService.Application.Features.Transactions.UpdateStatus;
using TransactionService.Domain.Entities.Transaction.Enums;

namespace TransactionService.Application.Test.Features.Transactions.UpdateStatus;

public sealed class UpdateTransactionStatusCommandValidatorTests
{
    private readonly UpdateTransactionStatusCommandValidator _validator = new();

    [Fact]
    public void Validate_approved_command_without_reason_has_no_errors()
    {
        // Arrange
        var command = new UpdateTransactionStatusCommand
        {
            TransactionId = Guid.NewGuid(),
            Status = TransactionStatus.Approved,
            RejectionReason = null,
        };

        // Act
        var result = _validator.Validate(command);

        // Asserts callback
        result.IsValid.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }

    [Fact]
    public void Validate_rejected_command_with_reason_has_no_errors()
    {
        // Arrange
        var command = new UpdateTransactionStatusCommand
        {
            TransactionId = Guid.NewGuid(),
            Status = TransactionStatus.Rejected,
            RejectionReason = "Transaction amount cannot exceed: 2000",
        };

        // Act
        var result = _validator.Validate(command);

        // Asserts callback
        result.IsValid.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }

    [Fact]
    public void Validate_empty_transaction_id_reports_domain_message()
    {
        // Arrange
        var command = new UpdateTransactionStatusCommand
        {
            TransactionId = Guid.Empty,
            Status = TransactionStatus.Approved,
        };

        // Act
        var result = _validator.Validate(command);

        // Asserts callback
        result.IsValid.Should().BeFalse();
        result.Errors.Select(error => error.ErrorMessage)
            .Should()
            .Contain("Transaction ID cannot be empty.");
    }

    [Theory]
    [InlineData(TransactionStatus.Pending)]
    [InlineData((TransactionStatus)99)]
    public void Validate_status_other_than_approved_or_rejected_reports_domain_message(
        TransactionStatus status
    )
    {
        // Arrange
        var command = new UpdateTransactionStatusCommand
        {
            TransactionId = Guid.NewGuid(),
            Status = status,
        };

        // Act
        var result = _validator.Validate(command);

        // Asserts callback
        result.IsValid.Should().BeFalse();
        result.Errors.Select(error => error.ErrorMessage)
            .Should()
            .Contain("Transaction status must be Approved or Rejected.");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_rejected_command_without_reason_reports_domain_message(
        string? rejectionReason
    )
    {
        // Arrange
        var command = new UpdateTransactionStatusCommand
        {
            TransactionId = Guid.NewGuid(),
            Status = TransactionStatus.Rejected,
            RejectionReason = rejectionReason,
        };

        // Act
        var result = _validator.Validate(command);

        // Asserts callback
        result.IsValid.Should().BeFalse();
        result.Errors.Select(error => error.ErrorMessage)
            .Should()
            .Contain("Rejection reason is required when rejecting a transaction.");
    }
}
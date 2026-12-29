using FluentAssertions;
using TransactionService.Domain.Entities.Transaction;
using TransactionService.Domain.Entities.Transaction.Enums;
using TransactionService.Domain.SharedKernel;
using TransactionService.Test.Data.Mothers;

namespace TransactionService.Domain.Test.Entities;

public sealed class TransactionTests
{
    [Fact]
    public void Create_with_valid_data_starts_pending_with_timestamps_in_utc()
    {
        // Arrange
        var occurredAtUtc = new DateTime(2026, 3, 10, 12, 30, 0, DateTimeKind.Utc);

        // Act
        var transaction = Transaction.Create(
            TransactionMother.DefaultSourceAccountId,
            TransactionMother.DefaultTargetAccountId,
            TransferType.External,
            150.50m,
            occurredAtUtc
        );

        // Asserts callback
        transaction.Id.Should().NotBe(Guid.Empty);
        transaction.SourceAccountId.Value.Should().Be(TransactionMother.DefaultSourceAccountId);
        transaction.TargetAccountId.Value.Should().Be(TransactionMother.DefaultTargetAccountId);
        transaction.Amount.Value.Should().Be(150.50m);
        transaction.TransferType.Should().Be(TransferType.External);
        transaction.Status.Should().Be(TransactionStatus.Pending);
        transaction.OccurredAtUtc.Should().Be(occurredAtUtc);
        transaction.CreatedAtUtc.Should().Be(occurredAtUtc);
        transaction.UpdatedAtUtc.Should().Be(occurredAtUtc);
        transaction.RejectionReason.Should().BeNull();
    }

    [Fact]
    public void Create_with_empty_source_account_throws_domain_exception()
    {
        // Arrange
        var sourceAccountId = Guid.Empty;

        // Act
        var exception = Record.Exception(
            () =>
                Transaction.Create(
                    sourceAccountId,
                    TransactionMother.DefaultTargetAccountId,
                    TransferType.Internal,
                    10m,
                    TransactionMother.DefaultOccurredAtUtc
                )
        );

        // Asserts callback
        exception.Should()
            .BeOfType<DomainException>()
            .Which.Message.Should()
            .Be("Source account ID cannot be empty.");
    }

    [Fact]
    public void Create_with_empty_target_account_throws_domain_exception()
    {
        // Arrange
        var targetAccountId = Guid.Empty;

        // Act
        var exception = Record.Exception(
            () =>
                Transaction.Create(
                    TransactionMother.DefaultSourceAccountId,
                    targetAccountId,
                    TransferType.Internal,
                    10m,
                    TransactionMother.DefaultOccurredAtUtc
                )
        );

        // Asserts callback
        exception.Should()
            .BeOfType<DomainException>()
            .Which.Message.Should()
            .Be("Target account ID cannot be empty.");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void Create_with_non_positive_amount_throws_domain_exception(decimal amount)
    {
        // Arrange
        var occurredAtUtc = TransactionMother.DefaultOccurredAtUtc;

        // Act
        var exception = Record.Exception(
            () =>
                Transaction.Create(
                    TransactionMother.DefaultSourceAccountId,
                    TransactionMother.DefaultTargetAccountId,
                    TransferType.Internal,
                    amount,
                    occurredAtUtc
                )
        );

        // Asserts callback
        exception.Should()
            .BeOfType<DomainException>()
            .Which.Message.Should()
            .Be("Transaction amount must be greater than zero.");
    }

    [Fact]
    public void Create_with_undefined_transfer_type_throws_domain_exception()
    {
        // Arrange
        var transferType = (TransferType)99;

        // Act
        var exception = Record.Exception(
            () =>
                Transaction.Create(
                    TransactionMother.DefaultSourceAccountId,
                    TransactionMother.DefaultTargetAccountId,
                    transferType,
                    10m,
                    TransactionMother.DefaultOccurredAtUtc
                )
        );

        // Asserts callback
        exception.Should().BeOfType<DomainException>();
    }

    [Fact]
    public void UpdateStatus_to_approved_sets_status_and_clears_rejection_reason()
    {
        // Arrange
        var transaction = TransactionMother.Create();
        var updatedAtUtc = TransactionMother.DefaultOccurredAtUtc.AddMinutes(5);

        // Act
        transaction.UpdateStatus(TransactionStatus.Approved, "ignored", updatedAtUtc);

        // Asserts callback
        transaction.Status.Should().Be(TransactionStatus.Approved);
        transaction.RejectionReason.Should().BeNull();
        transaction.UpdatedAtUtc.Should().Be(updatedAtUtc);
    }

    [Fact]
    public void UpdateStatus_to_rejected_stores_trimmed_rejection_reason()
    {
        // Arrange
        var transaction = TransactionMother.Create();
        var updatedAtUtc = TransactionMother.DefaultOccurredAtUtc.AddMinutes(5);

        // Act
        transaction.UpdateStatus(
            TransactionStatus.Rejected,
            "  Transaction amount cannot exceed: 2000  ",
            updatedAtUtc
        );

        // Asserts callback
        transaction.Status.Should().Be(TransactionStatus.Rejected);
        transaction.RejectionReason.Should().Be("Transaction amount cannot exceed: 2000");
        transaction.UpdatedAtUtc.Should().Be(updatedAtUtc);
    }

    [Fact]
    public void UpdateStatus_to_rejected_without_reason_throws_domain_exception()
    {
        // Arrange
        var transaction = TransactionMother.Create();
        var updatedAtUtc = TransactionMother.DefaultOccurredAtUtc.AddMinutes(5);

        // Act
        var exception = Record.Exception(
            () => transaction.UpdateStatus(TransactionStatus.Rejected, "   ", updatedAtUtc)
        );

        // Asserts callback
        exception.Should()
            .BeOfType<DomainException>()
            .Which.Message.Should()
            .Be("Rejection reason is required when rejecting a transaction.");
    }

    [Fact]
    public void UpdateStatus_to_pending_throws_domain_exception()
    {
        // Arrange
        var transaction = TransactionMother.Create();
        var updatedAtUtc = TransactionMother.DefaultOccurredAtUtc.AddMinutes(5);

        // Act
        var exception = Record.Exception(
            () => transaction.UpdateStatus(TransactionStatus.Pending, null, updatedAtUtc)
        );

        // Asserts callback
        exception.Should()
            .BeOfType<DomainException>()
            .Which.Message.Should()
            .Be("Transaction status must be Approved or Rejected.");
    }
}

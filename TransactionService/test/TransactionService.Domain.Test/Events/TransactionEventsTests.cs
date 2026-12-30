using FluentAssertions;
using TransactionService.Domain.Entities.Transaction.Enums;
using TransactionService.Domain.Entities.Transaction.Events;

namespace TransactionService.Domain.Test.Events;

public sealed class TransactionEventsTests
{
    [Fact]
    public void TransactionCreatedEvent_keeps_all_values()
    {
        // Arrange
        var transactionId = Guid.NewGuid();
        var sourceAccountId = Guid.NewGuid();
        var targetAccountId = Guid.NewGuid();
        var occurredAtUtc = new DateTime(2026, 4, 20, 15, 0, 0, DateTimeKind.Utc);

        // Act
        var createdEvent = new TransactionCreatedEvent
        {
            TransactionId = transactionId,
            SourceAccountId = sourceAccountId,
            TargetAccountId = targetAccountId,
            TransferType = TransferType.External,
            Amount = 1500.75m,
            Status = TransactionStatus.Pending,
            OccurredAtUtc = occurredAtUtc,
        };

        // Asserts callback
        createdEvent.TransactionId.Should().Be(transactionId);
        createdEvent.SourceAccountId.Should().Be(sourceAccountId);
        createdEvent.TargetAccountId.Should().Be(targetAccountId);
        createdEvent.TransferType.Should().Be(TransferType.External);
        createdEvent.Amount.Should().Be(1500.75m);
        createdEvent.Status.Should().Be(TransactionStatus.Pending);
        createdEvent.OccurredAtUtc.Should().Be(occurredAtUtc);
    }

    [Fact]
    public void TransactionValidatedEvent_keeps_all_values()
    {
        // Arrange
        var transactionId = Guid.NewGuid();
        const string rejectionReason = "Transaction amount cannot exceed: 2000";

        // Act
        var validatedEvent = new TransactionValidatedEvent
        {
            TransactionId = transactionId,
            Status = TransactionStatus.Rejected,
            RejectionReason = rejectionReason,
        };

        // Asserts callback
        validatedEvent.TransactionId.Should().Be(transactionId);
        validatedEvent.Status.Should().Be(TransactionStatus.Rejected);
        validatedEvent.RejectionReason.Should().Be(rejectionReason);
    }
}
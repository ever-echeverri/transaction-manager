using FluentAssertions;
using TransactionService.Domain.Entities.Transaction;
using TransactionService.Domain.Entities.Transaction.Enums;
using TransactionService.Test.Data.Mothers;

namespace TransactionService.Domain.Test.Entities;

public sealed class TransactionUtcTests
{
    [Fact]
    public void Create_with_local_occurred_at_converts_to_utc()
    {
        // Arrange
        var local = new DateTime(2026, 3, 10, 9, 30, 0, DateTimeKind.Local);
        var expected = local.ToUniversalTime();

        // Act
        var transaction = Transaction.Create(
            TransactionMother.DefaultSourceAccountId,
            TransactionMother.DefaultTargetAccountId,
            TransferType.Internal,
            10m,
            local
        );

        // Asserts callback
        transaction.OccurredAtUtc.Should().Be(expected);
        transaction.OccurredAtUtc.Kind.Should().Be(DateTimeKind.Utc);
        transaction.CreatedAtUtc.Should().Be(expected);
        transaction.UpdatedAtUtc.Should().Be(expected);
    }

    [Fact]
    public void Create_with_unspecified_occurred_at_assumes_utc()
    {
        // Arrange
        var unspecified = new DateTime(2026, 3, 10, 9, 30, 0, DateTimeKind.Unspecified);

        // Act
        var transaction = Transaction.Create(
            TransactionMother.DefaultSourceAccountId,
            TransactionMother.DefaultTargetAccountId,
            TransferType.Internal,
            10m,
            unspecified
        );

        // Asserts callback
        transaction.OccurredAtUtc.Should().Be(unspecified);
        transaction.OccurredAtUtc.Kind.Should().Be(DateTimeKind.Utc);
        transaction.CreatedAtUtc.Kind.Should().Be(DateTimeKind.Utc);
        transaction.UpdatedAtUtc.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public void UpdateStatus_with_unspecified_updated_at_assumes_utc()
    {
        // Arrange
        var transaction = TransactionMother.Create();
        var unspecified = new DateTime(2026, 3, 10, 12, 0, 0, DateTimeKind.Unspecified);

        // Act
        transaction.UpdateStatus(TransactionStatus.Approved, null, unspecified);

        // Asserts callback
        transaction.UpdatedAtUtc.Should().Be(unspecified);
        transaction.UpdatedAtUtc.Kind.Should().Be(DateTimeKind.Utc);
    }
}
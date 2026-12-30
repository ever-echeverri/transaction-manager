using FluentAssertions;
using AntiFraud.Worker.Domain.Entities.FraudAssessment;
using AntiFraud.Worker.Domain.Entities.Transaction.Enums;
using AntiFraud.Worker.Domain.SharedKernel;
using AntiFraud.Worker.Test.Data.Mothers;

namespace AntiFraud.Worker.Test.Domain;

public sealed class FraudAssessmentValidationTests
{
    private static FraudAssessment CreateValid(
        DateTime? occurredAtUtc = null,
        DateTime? evaluatedAtUtc = null,
        string? rejectionReason = null,
        TransactionStatus status = TransactionStatus.Approved
    )
    {
        var occurred = occurredAtUtc ?? TransactionMother.DefaultOccurredAtUtc;
        return FraudAssessment.Create(
            FraudAssessmentMother.DefaultTransactionId,
            TransactionMother.DefaultSourceAccountId,
            500m,
            TransferType.Internal,
            status,
            occurred,
            evaluatedAtUtc ?? occurred.AddMinutes(1),
            rejectionReason
        );
    }

    [Fact]
    public void Create_with_empty_transaction_id_throws_domain_exception()
    {
        // Arrange
        var occurredAtUtc = TransactionMother.DefaultOccurredAtUtc;

        // Act
        var exception = Record.Exception(
            () =>
                FraudAssessment.Create(
                    Guid.Empty,
                    TransactionMother.DefaultSourceAccountId,
                    500m,
                    TransferType.Internal,
                    TransactionStatus.Approved,
                    occurredAtUtc,
                    occurredAtUtc.AddMinutes(1),
                    null
                )
        );

        // Asserts callback
        exception.Should()
            .BeOfType<DomainException>()
            .Which.Message.Should()
            .Be("Transaction ID cannot be empty.");
    }

    [Fact]
    public void Create_with_undefined_transfer_type_throws_domain_exception()
    {
        // Arrange
        var occurredAtUtc = TransactionMother.DefaultOccurredAtUtc;

        // Act
        var exception = Record.Exception(
            () =>
                FraudAssessment.Create(
                    FraudAssessmentMother.DefaultTransactionId,
                    TransactionMother.DefaultSourceAccountId,
                    500m,
                    (TransferType)99,
                    TransactionStatus.Approved,
                    occurredAtUtc,
                    occurredAtUtc.AddMinutes(1),
                    null
                )
        );

        // Asserts callback
        exception.Should()
            .BeOfType<DomainException>()
            .Which.Message.Should()
            .Be("Transfer type is not valid.");
    }

    [Fact]
    public void Create_with_empty_source_account_throws_domain_exception()
    {
        // Arrange
        var occurredAtUtc = TransactionMother.DefaultOccurredAtUtc;

        // Act
        var exception = Record.Exception(
            () =>
                FraudAssessment.Create(
                    FraudAssessmentMother.DefaultTransactionId,
                    Guid.Empty,
                    500m,
                    TransferType.Internal,
                    TransactionStatus.Approved,
                    occurredAtUtc,
                    occurredAtUtc.AddMinutes(1),
                    null
                )
        );

        // Asserts callback
        exception.Should()
            .BeOfType<DomainException>()
            .Which.Message.Should()
            .Be("Source account ID cannot be empty.");
    }

    [Fact]
    public void Create_with_non_positive_amount_throws_domain_exception()
    {
        // Arrange
        var occurredAtUtc = TransactionMother.DefaultOccurredAtUtc;

        // Act
        var exception = Record.Exception(
            () =>
                FraudAssessment.Create(
                    FraudAssessmentMother.DefaultTransactionId,
                    TransactionMother.DefaultSourceAccountId,
                    0m,
                    TransferType.Internal,
                    TransactionStatus.Approved,
                    occurredAtUtc,
                    occurredAtUtc.AddMinutes(1),
                    null
                )
        );

        // Asserts callback
        exception.Should()
            .BeOfType<DomainException>()
            .Which.Message.Should()
            .Be("Transaction amount must be greater than zero.");
    }

    [Theory]
    [InlineData("   ")]
    public void Create_rejected_with_whitespace_reason_throws_domain_exception(string reason)
    {
        // Arrange
        var occurredAtUtc = TransactionMother.DefaultOccurredAtUtc;

        // Act
        var exception = Record.Exception(
            () =>
                FraudAssessment.Create(
                    FraudAssessmentMother.DefaultTransactionId,
                    TransactionMother.DefaultSourceAccountId,
                    500m,
                    TransferType.Internal,
                    TransactionStatus.Rejected,
                    occurredAtUtc,
                    occurredAtUtc.AddMinutes(1),
                    reason
                )
        );

        // Asserts callback
        exception.Should()
            .BeOfType<DomainException>()
            .Which.Message.Should()
            .Be("Rejection reason is required when rejecting a fraud assessment.");
    }

    [Fact]
    public void Create_rejected_trims_rejection_reason()
    {
        // Arrange
        var occurredAtUtc = TransactionMother.DefaultOccurredAtUtc;

        // Act
        var assessment = CreateValid(
            status: TransactionStatus.Rejected,
            rejectionReason: "  Transaction amount cannot exceed: 2000  "
        );

        // Asserts callback
        assessment.Status.Should().Be(TransactionStatus.Rejected);
        assessment.RejectionReason.Should().Be("Transaction amount cannot exceed: 2000");
    }

    [Fact]
    public void Create_with_local_timestamps_converts_to_utc()
    {
        // Arrange
        var localOccurred = new DateTime(2026, 3, 10, 9, 0, 0, DateTimeKind.Local);
        var localEvaluated = localOccurred.AddMinutes(5);

        // Act
        var assessment = CreateValid(
            occurredAtUtc: localOccurred,
            evaluatedAtUtc: localEvaluated
        );

        // Asserts callback
        assessment.OccurredAtUtc.Should().Be(localOccurred.ToUniversalTime());
        assessment.OccurredAtUtc.Kind.Should().Be(DateTimeKind.Utc);
        assessment.EvaluatedAtUtc.Should().Be(localEvaluated.ToUniversalTime());
        assessment.EvaluatedAtUtc.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public void Create_with_unspecified_timestamps_assumes_utc()
    {
        // Arrange
        var unspecifiedOccurred = new DateTime(
            2026,
            3,
            10,
            9,
            0,
            0,
            DateTimeKind.Unspecified
        );
        var unspecifiedEvaluated = unspecifiedOccurred.AddMinutes(5);

        // Act
        var assessment = CreateValid(
            occurredAtUtc: unspecifiedOccurred,
            evaluatedAtUtc: unspecifiedEvaluated
        );

        // Asserts callback
        assessment.OccurredAtUtc.Should().Be(unspecifiedOccurred);
        assessment.OccurredAtUtc.Kind.Should().Be(DateTimeKind.Utc);
        assessment.EvaluatedAtUtc.Should().Be(unspecifiedEvaluated);
        assessment.EvaluatedAtUtc.Kind.Should().Be(DateTimeKind.Utc);
    }
}
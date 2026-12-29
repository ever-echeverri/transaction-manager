using FluentAssertions;
using AntiFraud.Worker.Domain.Entities.FraudAssessment;
using AntiFraud.Worker.Domain.Entities.Transaction.Enums;
using AntiFraud.Worker.Domain.SharedKernel;
using AntiFraud.Worker.Test.Data.Mothers;

namespace AntiFraud.Worker.Test.Domain;

public sealed class FraudAssessmentTests
{
    [Fact]
    public void Create_approved_has_no_rejection_reason()
    {
        // Arrange
        var occurredAtUtc = TransactionMother.DefaultOccurredAtUtc;
        var evaluatedAtUtc = occurredAtUtc.AddMinutes(1);

        // Act
        var assessment = FraudAssessment.Create(
            FraudAssessmentMother.DefaultTransactionId,
            TransactionMother.DefaultSourceAccountId,
            500m,
            TransferType.External,
            TransactionStatus.Approved,
            occurredAtUtc,
            evaluatedAtUtc,
            "ignored"
        );

        // Asserts callback
        assessment.TransactionId.Should().Be(FraudAssessmentMother.DefaultTransactionId);
        assessment.SourceAccountId.Value.Should().Be(TransactionMother.DefaultSourceAccountId);
        assessment.Amount.Value.Should().Be(500m);
        assessment.TransferType.Should().Be(TransferType.External);
        assessment.Status.Should().Be(TransactionStatus.Approved);
        assessment.OccurredAtUtc.Should().Be(occurredAtUtc);
        assessment.EvaluatedAtUtc.Should().Be(evaluatedAtUtc);
        assessment.RejectionReason.Should().BeNull();
    }

    [Fact]
    public void Create_rejected_requires_reason()
    {
        // Arrange
        var occurredAtUtc = TransactionMother.DefaultOccurredAtUtc;
        var evaluatedAtUtc = occurredAtUtc.AddMinutes(1);
        string? rejectionReason = null;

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
                    evaluatedAtUtc,
                    rejectionReason
                )
        );

        // Asserts callback
        exception.Should().BeOfType<DomainException>();
    }

    [Fact]
    public void Create_with_pending_status_throws_domain_exception()
    {
        // Arrange
        var occurredAtUtc = TransactionMother.DefaultOccurredAtUtc;
        var evaluatedAtUtc = occurredAtUtc.AddMinutes(1);

        // Act
        var exception = Record.Exception(
            () =>
                FraudAssessment.Create(
                    FraudAssessmentMother.DefaultTransactionId,
                    TransactionMother.DefaultSourceAccountId,
                    500m,
                    TransferType.Internal,
                    TransactionStatus.Pending,
                    occurredAtUtc,
                    evaluatedAtUtc,
                    null
                )
        );

        // Asserts callback
        exception.Should()
            .BeOfType<DomainException>()
            .Which.Message.Should()
            .Be("Fraud assessment status must be Approved or Rejected.");
    }
}

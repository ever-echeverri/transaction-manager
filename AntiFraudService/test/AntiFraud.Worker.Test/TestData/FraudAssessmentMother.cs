using AntiFraud.Worker.Domain.Entities.FraudAssessment;
using AntiFraud.Worker.Domain.Entities.Transaction.Enums;

namespace AntiFraud.Worker.Test.Data.Mothers;

public static class FraudAssessmentMother
{
    public static readonly Guid DefaultTransactionId = Guid.Parse(
        "33333333-3333-3333-3333-333333333333"
    );

    public static FraudAssessment Create(
        Guid? transactionId = null,
        Guid? sourceAccountId = null,
        decimal amount = 100m,
        TransferType transferType = TransferType.Internal,
        TransactionStatus status = TransactionStatus.Approved,
        DateTime? occurredAtUtc = null,
        DateTime? evaluatedAtUtc = null,
        string? rejectionReason = null
    )
    {
        var occurred = occurredAtUtc ?? TransactionMother.DefaultOccurredAtUtc;
        return FraudAssessment.Create(
            transactionId ?? DefaultTransactionId,
            sourceAccountId ?? TransactionMother.DefaultSourceAccountId,
            amount,
            transferType,
            status,
            occurred,
            evaluatedAtUtc ?? occurred.AddMinutes(1),
            rejectionReason
        );
    }
}

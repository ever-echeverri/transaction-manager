namespace AntiFraud.Worker.Domain.Entities.FraudAssessment;

public sealed class FraudAssessment
{
    public Guid TransactionId { get; private set; }

    public Transaction.ValueObjects.AccountId SourceAccountId { get; private set; } = null!;

    public Transaction.ValueObjects.Amount Amount { get; private set; } = null!;

    public Transaction.Enums.TransactionStatus Status { get; private set; }

    public DateTime OccurredAtUtc { get; private set; }

    public DateTime EvaluatedAtUtc { get; private set; }

    public string? RejectionReason { get; private set; }

    private FraudAssessment() { }

    public static FraudAssessment Create(
        Guid transactionId,
        Guid sourceAccountId,
        decimal amount,
        Transaction.Enums.TransactionStatus status,
        DateTime occurredAtUtc,
        DateTime evaluatedAtUtc,
        string? rejectionReason
    )
    {
        if (transactionId == Guid.Empty)
            throw new SharedKernel.DomainException("Transaction ID cannot be empty.");

        if (status is not (Transaction.Enums.TransactionStatus.Approved or Transaction.Enums.TransactionStatus.Rejected))
            throw new SharedKernel.DomainException(
                "Fraud assessment status must be Approved or Rejected."
            );

        if (
            status == Transaction.Enums.TransactionStatus.Rejected
            && string.IsNullOrWhiteSpace(rejectionReason)
        )
            throw new SharedKernel.DomainException(
                "Rejection reason is required when rejecting a fraud assessment."
            );

        return new FraudAssessment
        {
            TransactionId = transactionId,
            SourceAccountId = Transaction.ValueObjects.AccountId.Create(
                sourceAccountId,
                "Source"
            ),
            Amount = Transaction.ValueObjects.Amount.Create(amount),
            Status = status,
            OccurredAtUtc = ToUtc(occurredAtUtc),
            EvaluatedAtUtc = ToUtc(evaluatedAtUtc),
            RejectionReason =
                status == Transaction.Enums.TransactionStatus.Rejected
                    ? rejectionReason!.Trim()
                    : null,
        };
    }

    private static DateTime ToUtc(DateTime value) =>
        value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc),
        };
}

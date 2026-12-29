using TransactionService.Domain.Entities.Transaction.Enums;

namespace TransactionService.Domain.Entities.Transaction;

public sealed class Transaction
{
    public Guid Id { get; private set; }

    public ValueObjects.AccountId SourceAccountId { get; private set; } = null!;

    public ValueObjects.AccountId TargetAccountId { get; private set; } = null!;

    public ValueObjects.Amount Amount { get; private set; } = null!;

    public TransferType TransferType { get; private set; }

    public TransactionStatus Status { get; private set; }

    public DateTime OccurredAtUtc { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime UpdatedAtUtc { get; private set; }

    public string? RejectionReason { get; private set; }

    private Transaction() { }

    public static Transaction Create(
        Guid sourceAccountId,
        Guid targetAccountId,
        TransferType transferType,
        decimal amount,
        DateTime occurredAtUtc
    )
    {
        var source = ValueObjects.AccountId.Create(sourceAccountId, "Source");
        var target = ValueObjects.AccountId.Create(targetAccountId, "Target");
        var amountValue = ValueObjects.Amount.Create(amount);

        if (!Enum.IsDefined(transferType))
            throw new SharedKernel.DomainException("Transfer type is not valid.");

        var occurred = ToUtc(occurredAtUtc);

        return new Transaction
        {
            Id = Guid.NewGuid(),
            SourceAccountId = source,
            TargetAccountId = target,
            Amount = amountValue,
            TransferType = transferType,
            Status = TransactionStatus.Pending,
            OccurredAtUtc = occurred,
            CreatedAtUtc = occurred,
            UpdatedAtUtc = occurred,
            RejectionReason = null,
        };
    }

    public void UpdateStatus(
        TransactionStatus status,
        string? rejectionReason,
        DateTime updatedAtUtc
    )
    {
        if (status is not (TransactionStatus.Approved or TransactionStatus.Rejected))
            throw new SharedKernel.DomainException(
                "Transaction status must be Approved or Rejected."
            );

        if (status == TransactionStatus.Rejected && string.IsNullOrWhiteSpace(rejectionReason))
            throw new SharedKernel.DomainException(
                "Rejection reason is required when rejecting a transaction."
            );

        Status = status;
        RejectionReason =
            status == TransactionStatus.Rejected ? rejectionReason!.Trim() : null;
        UpdatedAtUtc = ToUtc(updatedAtUtc);
    }

    private static DateTime ToUtc(DateTime value) =>
        value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc),
        };
}

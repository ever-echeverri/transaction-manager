using TransactionService.Domain.Entities.Transaction.Enums;

namespace TransactionService.Domain.Entities.Transaction.Events;

public sealed record TransactionCreatedEvent
{
    public Guid TransactionId { get; init; }

    public Guid SourceAccountId { get; init; }

    public Guid TargetAccountId { get; init; }

    public TransferType TransferType { get; init; }

    public decimal Amount { get; init; }

    public TransactionStatus Status { get; init; }

    public DateTime OccurredAtUtc { get; init; }
}

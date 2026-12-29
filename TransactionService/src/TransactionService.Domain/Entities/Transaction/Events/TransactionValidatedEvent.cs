using TransactionService.Domain.Entities.Transaction.Enums;

namespace TransactionService.Domain.Entities.Transaction.Events;

public sealed record TransactionValidatedEvent
{
    public Guid TransactionId { get; init; }

    public TransactionStatus Status { get; init; }

    public string? RejectionReason { get; init; }
}

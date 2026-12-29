using AntiFraud.Worker.Domain.Entities.Transaction.Enums;

namespace AntiFraud.Worker.Domain.Entities.FraudAssessment.Events;

public sealed record TransactionValidatedEvent
{
    public Guid TransactionId { get; init; }

    public TransactionStatus Status { get; init; }

    public string? RejectionReason { get; init; }
}

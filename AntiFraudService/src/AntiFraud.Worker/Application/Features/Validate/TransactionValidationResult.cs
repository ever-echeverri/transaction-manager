using AntiFraud.Worker.Domain.Entities.Transaction.Enums;

namespace AntiFraud.Worker.Application.Features.Validate;

public sealed record TransactionValidationResult
{
    public bool Skipped { get; init; }

    public Guid TransactionId { get; init; }

    public TransactionStatus Status { get; init; }

    public string? RejectionReason { get; init; }
}

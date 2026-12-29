using TransactionService.Domain.Entities.Transaction;
using TransactionService.Domain.Entities.Transaction.Enums;

namespace TransactionService.Application.Features.Transactions;

public sealed record TransactionDto
{
    public Guid Id { get; init; }

    public Guid SourceAccountId { get; init; }

    public Guid TargetAccountId { get; init; }

    public TransferType TransferType { get; init; }

    public decimal Amount { get; init; }

    public TransactionStatus Status { get; init; }

    public DateTime OccurredAtUtc { get; init; }

    public DateTime CreatedAtUtc { get; init; }

    public DateTime UpdatedAtUtc { get; init; }

    public string? RejectionReason { get; init; }

    public static TransactionDto From(Transaction transaction) =>
        new()
        {
            Id = transaction.Id,
            SourceAccountId = transaction.SourceAccountId.Value,
            TargetAccountId = transaction.TargetAccountId.Value,
            TransferType = transaction.TransferType,
            Amount = transaction.Amount.Value,
            Status = transaction.Status,
            OccurredAtUtc = transaction.OccurredAtUtc,
            CreatedAtUtc = transaction.CreatedAtUtc,
            UpdatedAtUtc = transaction.UpdatedAtUtc,
            RejectionReason = transaction.RejectionReason,
        };
}

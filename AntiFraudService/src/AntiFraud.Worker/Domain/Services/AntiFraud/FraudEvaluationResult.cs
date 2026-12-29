using AntiFraud.Worker.Domain.Entities.Transaction.Enums;

namespace AntiFraud.Worker.Domain.Services.AntiFraud;

public sealed record FraudEvaluationResult
{
    public TransactionStatus Status { get; init; }

    public string? RejectionReason { get; init; }

    public bool IsApproved => Status == TransactionStatus.Approved;

    public static FraudEvaluationResult Approved() =>
        new() { Status = TransactionStatus.Approved, RejectionReason = null };

    public static FraudEvaluationResult Rejected(string rejectionReason) =>
        new() { Status = TransactionStatus.Rejected, RejectionReason = rejectionReason };
}

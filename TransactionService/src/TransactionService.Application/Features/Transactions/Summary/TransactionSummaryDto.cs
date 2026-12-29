namespace TransactionService.Application.Features.Transactions.Summary;

public sealed record TransactionSummaryDto
{
    public int TotalCount { get; init; }

    public int PendingCount { get; init; }

    public int ApprovedCount { get; init; }

    public int RejectedCount { get; init; }

    public decimal TotalAmount { get; init; }

    public decimal PendingAmount { get; init; }

    public decimal ApprovedAmount { get; init; }

    public decimal RejectedAmount { get; init; }
}

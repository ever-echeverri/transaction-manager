namespace TransactionService.Application.Features.Transactions.List;

public sealed record ListTransactionsResult
{
    public IReadOnlyList<TransactionDto> Items { get; init; } = [];

    public int Page { get; init; }

    public int PageSize { get; init; }

    public int TotalCount { get; init; }

    public int TotalPages { get; init; }
}

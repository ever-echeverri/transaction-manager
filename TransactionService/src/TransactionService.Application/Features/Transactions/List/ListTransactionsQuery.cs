using MediatR;
using TransactionService.Domain.Entities.Transaction.Enums;

namespace TransactionService.Application.Features.Transactions.List;

public sealed record ListTransactionsQuery : IRequest<ListTransactionsResult>
{
    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = 10;

    public string? SearchTerm { get; init; }

    public TransactionStatus? Status { get; init; }

    public string? SortBy { get; init; }

    public string? SortOrder { get; init; }
}

using MediatR;
using TransactionService.Domain.Repositories;

namespace TransactionService.Application.Features.Transactions.List;

public sealed class ListTransactionsQueryHandler
    : IRequestHandler<ListTransactionsQuery, ListTransactionsResult>
{
    public const int DefaultPageSize = 10;
    public const int MaxPageSize = 100;
    public const string DefaultSortBy = "createdAtUtc";
    public const string DefaultSortOrder = "desc";

    private static readonly string[] AllowedSortBy =
    [
        "createdAtUtc",
        "occurredAtUtc",
        "amount",
        "status",
        "transferType",
    ];

    private readonly ITransactionRepository _repository;

    public ListTransactionsQueryHandler(ITransactionRepository repository)
    {
        _repository = repository;
    }

    public async Task<ListTransactionsResult> Handle(
        ListTransactionsQuery request,
        CancellationToken cancellationToken
    )
    {
        var page = request.Page < 1 ? 1 : request.Page;
        var pageSize =
            request.PageSize <= 0 ? DefaultPageSize : Math.Min(request.PageSize, MaxPageSize);
        var sortBy = NormalizeSortBy(request.SortBy);
        var sortOrder = NormalizeSortOrder(request.SortOrder);
        var searchTerm = string.IsNullOrWhiteSpace(request.SearchTerm)
            ? null
            : request.SearchTerm.Trim();

        var (items, totalCount) = await _repository.ListAsync(
            page,
            pageSize,
            searchTerm,
            request.Status,
            sortBy,
            sortOrder,
            cancellationToken
        );

        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);

        return new ListTransactionsResult
        {
            Items = items.Select(TransactionDto.From).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = totalPages,
        };
    }

    public static string NormalizeSortBy(string? sortBy)
    {
        if (string.IsNullOrWhiteSpace(sortBy))
            return DefaultSortBy;

        var trimmed = sortBy.Trim();
        var match = AllowedSortBy.FirstOrDefault(candidate =>
            string.Equals(candidate, trimmed, StringComparison.OrdinalIgnoreCase)
        );
        return match ?? DefaultSortBy;
    }

    public static string NormalizeSortOrder(string? sortOrder)
    {
        return string.Equals(sortOrder?.Trim(), "asc", StringComparison.OrdinalIgnoreCase)
            ? "asc"
            : DefaultSortOrder;
    }
}

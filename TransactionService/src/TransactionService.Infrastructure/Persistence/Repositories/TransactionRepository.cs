using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using TransactionService.Domain.Entities.Transaction;
using TransactionService.Domain.Entities.Transaction.Enums;
using TransactionService.Domain.Entities.Transaction.ValueObjects;
using TransactionService.Domain.Repositories;

namespace TransactionService.Infrastructure.Persistence.Repositories;

public sealed class TransactionRepository : ITransactionRepository
{
    private readonly TransactionDbContext _context;

    public TransactionRepository(TransactionDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(Transaction transaction, CancellationToken cancellationToken = default)
    {
        await _context.Transactions.AddAsync(transaction, cancellationToken).ConfigureAwait(false);
    }

    public async Task<Transaction?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default
    )
    {
        return await _context
            .Transactions.FirstOrDefaultAsync(transaction => transaction.Id == id, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<(IReadOnlyList<Transaction> Items, int TotalCount)> ListAsync(
        int page,
        int pageSize,
        string? searchTerm,
        TransactionStatus? status,
        string sortBy,
        string sortOrder,
        CancellationToken cancellationToken = default
    )
    {
        IQueryable<Transaction> query = _context.Transactions.AsNoTracking();

        if (status.HasValue)
            query = query.Where(transaction => transaction.Status == status.Value);

        if (!string.IsNullOrWhiteSpace(searchTerm))
            query = ApplySearch(query, searchTerm.Trim());

        var totalCount = await query.CountAsync(cancellationToken).ConfigureAwait(false);

        query = ApplySort(query, sortBy, sortOrder);

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return (items, totalCount);
    }

    public async Task<TransactionSummary> GetSummaryAsync(
        CancellationToken cancellationToken = default
    )
    {
        var query = _context.Transactions.AsNoTracking();

        var totalCount = await query.CountAsync(cancellationToken).ConfigureAwait(false);
        var pendingCount = await query
            .CountAsync(
                transaction => transaction.Status == TransactionStatus.Pending,
                cancellationToken
            )
            .ConfigureAwait(false);
        var approvedCount = await query
            .CountAsync(
                transaction => transaction.Status == TransactionStatus.Approved,
                cancellationToken
            )
            .ConfigureAwait(false);
        var rejectedCount = await query
            .CountAsync(
                transaction => transaction.Status == TransactionStatus.Rejected,
                cancellationToken
            )
            .ConfigureAwait(false);
        var pendingAmount = await query
            .Where(transaction => transaction.Status == TransactionStatus.Pending)
            .SumAsync(transaction => (decimal?)transaction.Amount.Value, cancellationToken)
            .ConfigureAwait(false);
        var approvedAmount = await query
            .Where(transaction => transaction.Status == TransactionStatus.Approved)
            .SumAsync(transaction => (decimal?)transaction.Amount.Value, cancellationToken)
            .ConfigureAwait(false);
        var rejectedAmount = await query
            .Where(transaction => transaction.Status == TransactionStatus.Rejected)
            .SumAsync(transaction => (decimal?)transaction.Amount.Value, cancellationToken)
            .ConfigureAwait(false);

        return new TransactionSummary
        {
            TotalCount = totalCount,
            PendingCount = pendingCount,
            ApprovedCount = approvedCount,
            RejectedCount = rejectedCount,
            TotalAmount = (pendingAmount ?? 0m) + (approvedAmount ?? 0m) + (rejectedAmount ?? 0m),
            PendingAmount = pendingAmount ?? 0m,
            ApprovedAmount = approvedAmount ?? 0m,
            RejectedAmount = rejectedAmount ?? 0m,
        };
    }

    private static IQueryable<Transaction> ApplySearch(
        IQueryable<Transaction> query,
        string searchTerm
    )
    {
        var mappedStatuses = Enum.GetValues<TransactionStatus>()
            .Where(status =>
                status.ToString().Contains(searchTerm, StringComparison.OrdinalIgnoreCase)
            )
            .ToArray();
        var mappedTransferTypes = Enum.GetValues<TransferType>()
            .Where(type => type.ToString().Contains(searchTerm, StringComparison.OrdinalIgnoreCase))
            .ToArray();
        var pattern = $"%{EscapeLike(searchTerm)}%";

        if (Guid.TryParse(searchTerm, out var accountOrTransactionId))
        {
            var accountId = AccountId.From(accountOrTransactionId);
            return query.Where(transaction =>
                transaction.Id == accountOrTransactionId
                || transaction.SourceAccountId == accountId
                || transaction.TargetAccountId == accountId
                || mappedStatuses.Contains(transaction.Status)
                || mappedTransferTypes.Contains(transaction.TransferType)
                || (
                    transaction.RejectionReason != null
                    && EF.Functions.ILike(transaction.RejectionReason, pattern)
                )
            );
        }

        return query.Where(transaction =>
            mappedStatuses.Contains(transaction.Status)
            || mappedTransferTypes.Contains(transaction.TransferType)
            || (
                transaction.RejectionReason != null
                && EF.Functions.ILike(transaction.RejectionReason, pattern)
            )
        );
    }

    private static IQueryable<Transaction> ApplySort(
        IQueryable<Transaction> query,
        string sortBy,
        string sortOrder
    )
    {
        var descending = !string.Equals(sortOrder, "asc", StringComparison.OrdinalIgnoreCase);

        return sortBy switch
        {
            "occurredAtUtc" => Order(query, transaction => transaction.OccurredAtUtc, descending),
            "amount" => Order(query, transaction => transaction.Amount.Value, descending),
            "status" => Order(query, transaction => transaction.Status, descending),
            "transferType" => Order(query, transaction => transaction.TransferType, descending),
            _ => Order(query, transaction => transaction.CreatedAtUtc, descending),
        };
    }

    private static IQueryable<Transaction> Order<TKey>(
        IQueryable<Transaction> query,
        Expression<Func<Transaction, TKey>> keySelector,
        bool descending
    )
    {
        return descending ? query.OrderByDescending(keySelector) : query.OrderBy(keySelector);
    }

    private static string EscapeLike(string value)
    {
        return value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
    }
}

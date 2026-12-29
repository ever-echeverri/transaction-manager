using TransactionService.Domain.Entities.Transaction;
using TransactionService.Domain.Entities.Transaction.Enums;

namespace TransactionService.Domain.Repositories;

public interface ITransactionRepository
{
    Task AddAsync(Transaction transaction, CancellationToken cancellationToken = default);

    Task<Transaction?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<Transaction> Items, int TotalCount)> ListAsync(
        int page,
        int pageSize,
        string? searchTerm,
        TransactionStatus? status,
        string sortBy,
        string sortOrder,
        CancellationToken cancellationToken = default
    );

    Task<TransactionSummary> GetSummaryAsync(CancellationToken cancellationToken = default);
}

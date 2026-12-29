using MediatR;
using TransactionService.Domain.Entities.Transaction.Enums;

namespace TransactionService.Application.Features.Transactions.Create;

public sealed record CreateTransactionCommand : IRequest<TransactionDto>
{
    public Guid SourceAccountId { get; init; }

    public Guid TargetAccountId { get; init; }

    public TransferType TransferType { get; init; }

    public decimal Amount { get; init; }
}

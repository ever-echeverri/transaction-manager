using MediatR;
using TransactionService.Domain.Entities.Transaction.Enums;

namespace TransactionService.Application.Features.Transactions.UpdateStatus;

public sealed record UpdateTransactionStatusCommand : IRequest<TransactionDto>
{
    public Guid TransactionId { get; init; }

    public TransactionStatus Status { get; init; }

    public string? RejectionReason { get; init; }
}

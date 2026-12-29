using MediatR;

namespace TransactionService.Application.Features.Transactions.GetById;

public sealed record GetTransactionByIdQuery : IRequest<TransactionDto?>
{
    public Guid Id { get; init; }
}

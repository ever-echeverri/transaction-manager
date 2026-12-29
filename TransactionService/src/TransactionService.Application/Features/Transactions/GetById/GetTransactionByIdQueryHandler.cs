using MediatR;
using TransactionService.Domain.Repositories;

namespace TransactionService.Application.Features.Transactions.GetById;

public sealed class GetTransactionByIdQueryHandler
    : IRequestHandler<GetTransactionByIdQuery, TransactionDto?>
{
    private readonly ITransactionRepository _repository;

    public GetTransactionByIdQueryHandler(ITransactionRepository repository)
    {
        _repository = repository;
    }

    public async Task<TransactionDto?> Handle(
        GetTransactionByIdQuery request,
        CancellationToken cancellationToken
    )
    {
        var transaction = await _repository.GetByIdAsync(request.Id, cancellationToken);
        return transaction is null ? null : TransactionDto.From(transaction);
    }
}

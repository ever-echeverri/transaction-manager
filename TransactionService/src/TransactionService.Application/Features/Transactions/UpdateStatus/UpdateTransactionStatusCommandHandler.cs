using MediatR;
using TransactionService.Domain.Entities.Transaction.Exceptions;
using TransactionService.Domain.Repositories;

namespace TransactionService.Application.Features.Transactions.UpdateStatus;

public sealed class UpdateTransactionStatusCommandHandler
    : IRequestHandler<UpdateTransactionStatusCommand, TransactionDto>
{
    private readonly ITransactionRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public UpdateTransactionStatusCommandHandler(
        ITransactionRepository repository,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider
    )
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task<TransactionDto> Handle(
        UpdateTransactionStatusCommand request,
        CancellationToken cancellationToken
    )
    {
        var transaction =
            await _repository.GetByIdAsync(request.TransactionId, cancellationToken)
            ?? throw new TransactionNotFoundException(request.TransactionId);

        transaction.UpdateStatus(
            request.Status,
            request.RejectionReason,
            _timeProvider.GetUtcNow().UtcDateTime
        );

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return TransactionDto.From(transaction);
    }
}

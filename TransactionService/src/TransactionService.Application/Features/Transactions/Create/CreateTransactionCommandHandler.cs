using MediatR;
using Microsoft.Extensions.Logging;
using TransactionService.Domain.Entities.Transaction;
using TransactionService.Domain.Entities.Transaction.Events;
using TransactionService.Domain.Repositories;
using TransactionService.Domain.Services.Messaging;

namespace TransactionService.Application.Features.Transactions.Create;

public sealed class CreateTransactionCommandHandler
    : IRequestHandler<CreateTransactionCommand, TransactionDto>
{
    private readonly ITransactionRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEventPublisher _eventPublisher;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<CreateTransactionCommandHandler> _logger;

    public CreateTransactionCommandHandler(
        ITransactionRepository repository,
        IUnitOfWork unitOfWork,
        IEventPublisher eventPublisher,
        TimeProvider timeProvider,
        ILogger<CreateTransactionCommandHandler> logger
    )
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _eventPublisher = eventPublisher;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<TransactionDto> Handle(
        CreateTransactionCommand request,
        CancellationToken cancellationToken
    )
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var transaction = Transaction.Create(
            request.SourceAccountId,
            request.TargetAccountId,
            request.TransferType,
            request.Amount,
            now
        );

        await _repository.AddAsync(transaction, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        try
        {
            await _eventPublisher.PublishTransactionCreatedAsync(
                new TransactionCreatedEvent
                {
                    TransactionId = transaction.Id,
                    SourceAccountId = transaction.SourceAccountId.Value,
                    TargetAccountId = transaction.TargetAccountId.Value,
                    TransferType = transaction.TransferType,
                    Amount = transaction.Amount.Value,
                    Status = transaction.Status,
                    OccurredAtUtc = transaction.OccurredAtUtc,
                },
                cancellationToken
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to publish transactions.created event for transaction {TransactionId}.",
                transaction.Id
            );
        }

        return TransactionDto.From(transaction);
    }
}

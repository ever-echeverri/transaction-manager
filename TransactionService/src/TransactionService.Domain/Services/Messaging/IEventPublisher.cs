using TransactionService.Domain.Entities.Transaction.Events;

namespace TransactionService.Domain.Services.Messaging;

public interface IEventPublisher
{
    Task PublishTransactionCreatedAsync(
        TransactionCreatedEvent @event,
        CancellationToken cancellationToken = default
    );
}

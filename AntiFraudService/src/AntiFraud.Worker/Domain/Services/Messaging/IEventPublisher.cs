using AntiFraud.Worker.Domain.Entities.FraudAssessment.Events;

namespace AntiFraud.Worker.Domain.Services.Messaging;

public interface IEventPublisher
{
    Task PublishTransactionValidatedAsync(
        TransactionValidatedEvent @event,
        CancellationToken cancellationToken = default
    );
}

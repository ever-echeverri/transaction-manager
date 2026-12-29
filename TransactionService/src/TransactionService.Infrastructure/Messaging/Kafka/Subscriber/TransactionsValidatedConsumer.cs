using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TransactionService.Application.Features.Transactions.UpdateStatus;
using TransactionService.Domain.Entities.Transaction.Events;

namespace TransactionService.Infrastructure.Messaging.Kafka.Subscriber;

public sealed class TransactionsValidatedConsumer
    : KafkaConsumerBackgroundService<TransactionValidatedEvent>
{
    public TransactionsValidatedConsumer(
        IServiceScopeFactory scopeFactory,
        IOptions<KafkaOptions> options,
        ILogger<TransactionsValidatedConsumer> logger
    )
        : base(scopeFactory, options, logger) { }

    protected override string Topic => Options.Topics.TransactionsValidated;

    protected override async Task HandleMessageAsync(
        TransactionValidatedEvent message,
        IServiceProvider services,
        CancellationToken cancellationToken
    )
    {
        var sender = services.GetRequiredService<ISender>();
        await sender.Send(
            new UpdateTransactionStatusCommand
            {
                TransactionId = message.TransactionId,
                Status = message.Status,
                RejectionReason = message.RejectionReason,
            },
            cancellationToken
        );
    }
}

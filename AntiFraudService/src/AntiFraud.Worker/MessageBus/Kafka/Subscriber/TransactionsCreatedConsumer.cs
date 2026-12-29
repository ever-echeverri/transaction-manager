using AntiFraud.Worker.Application.Features.Validate;
using AntiFraud.Worker.Domain.Entities.Transaction.Events;
using MediatR;
using Microsoft.Extensions.Options;

namespace AntiFraud.Worker.MessageBus.Kafka.Subscriber;

public sealed class TransactionsCreatedConsumer
    : KafkaConsumerBackgroundService<TransactionCreatedEvent>
{
    public TransactionsCreatedConsumer(
        IServiceScopeFactory scopeFactory,
        IOptions<KafkaOptions> options,
        ILogger<TransactionsCreatedConsumer> logger
    )
        : base(scopeFactory, options, logger) { }

    protected override string Topic => Options.Topics.TransactionsCreated;

    protected override async Task HandleMessageAsync(
        TransactionCreatedEvent message,
        IServiceProvider services,
        CancellationToken cancellationToken
    )
    {
        var sender = services.GetRequiredService<ISender>();
        await sender.Send(
            new ValidateTransactionCommand
            {
                TransactionId = message.TransactionId,
                SourceAccountId = message.SourceAccountId,
                TargetAccountId = message.TargetAccountId,
                TransferType = message.TransferType,
                Amount = message.Amount,
                Status = message.Status,
                OccurredAtUtc = message.OccurredAtUtc,
            },
            cancellationToken
        );
    }
}

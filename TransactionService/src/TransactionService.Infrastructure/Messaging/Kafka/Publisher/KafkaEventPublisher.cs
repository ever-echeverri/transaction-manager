using System.Text.Json;
using Confluent.Kafka;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TransactionService.Domain.Entities.Transaction.Events;
using TransactionService.Domain.Services.Messaging;
using TransactionService.Infrastructure.Serialization;

namespace TransactionService.Infrastructure.Messaging.Kafka.Publisher;

public sealed class KafkaEventPublisher : IEventPublisher
{
    private readonly IProducer<string, string> _producer;
    private readonly KafkaOptions _options;
    private readonly ILogger<KafkaEventPublisher> _logger;

    public KafkaEventPublisher(
        IProducer<string, string> producer,
        IOptions<KafkaOptions> options,
        ILogger<KafkaEventPublisher> logger
    )
    {
        _producer = producer;
        _options = options.Value;
        _logger = logger;
    }

    public Task PublishTransactionCreatedAsync(
        TransactionCreatedEvent @event,
        CancellationToken cancellationToken = default
    )
    {
        var topic = ResolveTopic(
            _options.Topics.TransactionsCreated,
            "Kafka:Topics:TransactionsCreated"
        );
        return PublishAsync(topic, @event.TransactionId, @event, cancellationToken);
    }

    private async Task PublishAsync<TMessage>(
        string topic,
        Guid key,
        TMessage message,
        CancellationToken cancellationToken
    )
    {
        var payload = JsonSerializer.Serialize(message, KafkaJsonSerializerOptions.Default);
        var result = await _producer
            .ProduceAsync(
                topic,
                new Message<string, string> { Key = key.ToString(), Value = payload },
                cancellationToken
            )
            .ConfigureAwait(false);

        _logger.LogInformation(
            "Published {MessageType} to {Topic} (partition {Partition}, offset {Offset}).",
            typeof(TMessage).Name,
            result.Topic,
            result.Partition.Value,
            result.Offset.Value
        );
    }

    private static string ResolveTopic(string topic, string configurationKey)
    {
        if (string.IsNullOrWhiteSpace(topic))
            throw new InvalidOperationException($"{configurationKey} is not configured.");

        return topic;
    }
}

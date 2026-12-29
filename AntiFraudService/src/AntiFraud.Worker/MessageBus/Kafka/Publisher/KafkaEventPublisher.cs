using System.Text.Json;
using AntiFraud.Worker.Domain.Entities.FraudAssessment.Events;
using AntiFraud.Worker.Domain.Services.Messaging;
using Confluent.Kafka;
using Microsoft.Extensions.Options;

namespace AntiFraud.Worker.MessageBus.Kafka.Publisher;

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

    public Task PublishTransactionValidatedAsync(
        TransactionValidatedEvent @event,
        CancellationToken cancellationToken = default
    )
    {
        var topic = ResolveTopic(
            _options.Topics.TransactionsValidated,
            "Kafka:Topics:TransactionsValidated"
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

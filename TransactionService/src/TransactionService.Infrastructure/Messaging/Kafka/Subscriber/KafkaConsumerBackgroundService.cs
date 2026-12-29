using System.Text.Json;
using Confluent.Kafka;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TransactionService.Infrastructure.Serialization;

namespace TransactionService.Infrastructure.Messaging.Kafka.Subscriber;

public abstract class KafkaConsumerBackgroundService<TMessage> : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly KafkaOptions _options;
    private readonly ILogger _logger;

    protected KafkaConsumerBackgroundService(
        IServiceScopeFactory scopeFactory,
        IOptions<KafkaOptions> options,
        ILogger logger
    )
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected KafkaOptions Options => _options;

    protected abstract string Topic { get; }

    protected abstract Task HandleMessageAsync(
        TMessage message,
        IServiceProvider services,
        CancellationToken cancellationToken
    );

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var consumerName = GetType().Name;

        if (string.IsNullOrWhiteSpace(_options.BootstrapServers))
        {
            _logger.LogError(
                "Kafka:BootstrapServers is not configured; {Consumer} will not start.",
                consumerName
            );
            return;
        }

        if (string.IsNullOrWhiteSpace(Topic))
        {
            _logger.LogError(
                "Kafka topic is not configured for {Consumer}; it will not start.",
                consumerName
            );
            return;
        }

        if (string.IsNullOrWhiteSpace(_options.GroupId))
        {
            _logger.LogError(
                "Kafka:GroupId is not configured; {Consumer} will not start.",
                consumerName
            );
            return;
        }

        await Task.Yield();

        var config = new ConsumerConfig
        {
            BootstrapServers = _options.BootstrapServers,
            GroupId = _options.GroupId,
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = true,
            AllowAutoCreateTopics = true,
        };

        try
        {
            using var consumer = new ConsumerBuilder<string, string>(config).Build();
            consumer.Subscribe(Topic);
            _logger.LogInformation("{Consumer} subscribed to topic {Topic}.", consumerName, Topic);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var result = consumer.Consume(TimeSpan.FromMilliseconds(500));
                    if (result?.Message?.Value is null)
                        continue;

                    TMessage? message;
                    try
                    {
                        message = JsonSerializer.Deserialize<TMessage>(
                            result.Message.Value,
                            KafkaJsonSerializerOptions.Default
                        );
                    }
                    catch (JsonException ex)
                    {
                        _logger.LogError(
                            ex,
                            "Invalid JSON received on {Topic} at offset {Offset}.",
                            Topic,
                            result.Offset.Value
                        );
                        continue;
                    }

                    if (message is null)
                    {
                        _logger.LogError(
                            "Empty message received on {Topic} at offset {Offset}.",
                            Topic,
                            result.Offset.Value
                        );
                        continue;
                    }

                    using var scope = _scopeFactory.CreateScope();
                    await HandleMessageAsync(message, scope.ServiceProvider, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (ConsumeException ex) when (ex.Error.Code == ErrorCode.UnknownTopicOrPart)
                {
                    _logger.LogWarning(
                        "Topic {Topic} is not available yet; retrying.",
                        Topic
                    );
                    await DelayAfterErrorAsync(stoppingToken);
                }
                catch (ConsumeException ex)
                {
                    _logger.LogError(ex, "Kafka consume error on topic {Topic}.", Topic);
                    await DelayAfterErrorAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing message on topic {Topic}.", Topic);
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Graceful shutdown.
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Consumer} stopped unexpectedly.", consumerName);
        }
    }

    private static async Task DelayAfterErrorAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Ignore shutdown.
        }
    }
}

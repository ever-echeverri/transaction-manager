namespace AntiFraud.Worker.MessageBus.Kafka;

public sealed class KafkaTopicsOptions
{
    public string TransactionsCreated { get; set; } = string.Empty;

    public string TransactionsValidated { get; set; } = string.Empty;
}

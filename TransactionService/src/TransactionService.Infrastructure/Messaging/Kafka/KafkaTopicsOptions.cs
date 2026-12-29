namespace TransactionService.Infrastructure.Messaging.Kafka;

public sealed class KafkaTopicsOptions
{
    public string TransactionsCreated { get; set; } = string.Empty;

    public string TransactionsValidated { get; set; } = string.Empty;
}

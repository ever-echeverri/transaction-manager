using System.Text.Json;
using FluentAssertions;
using AntiFraud.Worker.Domain.Entities.FraudAssessment.Events;
using AntiFraud.Worker.Domain.Entities.Transaction.Enums;
using AntiFraud.Worker.Domain.Entities.Transaction.Events;
using AntiFraud.Worker.MessageBus.Kafka;
using AntiFraud.Worker.Test.Data.Mothers;

namespace AntiFraud.Worker.Test.MessageBus.Kafka;

public sealed class KafkaJsonSerializerOptionsTests
{
    [Fact]
    public void Serialize_transaction_validated_uses_camel_case_and_numeric_status()
    {
        // Arrange
        var validatedEvent = new TransactionValidatedEvent
        {
            TransactionId = FraudAssessmentMother.DefaultTransactionId,
            Status = TransactionStatus.Rejected,
            RejectionReason = "Transaction amount cannot exceed: 2000",
        };

        // Act
        var json = JsonSerializer.Serialize(validatedEvent, KafkaJsonSerializerOptions.Default);
        using var document = JsonDocument.Parse(json);

        // Asserts callback
        document.RootElement.GetProperty("transactionId").GetGuid().Should().Be(FraudAssessmentMother.DefaultTransactionId);
        document.RootElement.GetProperty("status").GetInt32().Should().Be((int)TransactionStatus.Rejected);
        document.RootElement.GetProperty("rejectionReason").GetString().Should().Be("Transaction amount cannot exceed: 2000");
    }

    [Fact]
    public void Deserialize_transaction_created_reads_camel_case_and_numeric_enums()
    {
        // Arrange
        const string json = """
            {
              "transactionId": "44444444-4444-4444-4444-444444444444",
              "sourceAccountId": "11111111-1111-1111-1111-111111111111",
              "targetAccountId": "22222222-2222-2222-2222-222222222222",
              "transferType": 2,
              "amount": 1500.75,
              "status": 1,
              "occurredAtUtc": "2026-04-20T15:00:00Z"
            }
            """;

        // Act
        var createdEvent = JsonSerializer.Deserialize<TransactionCreatedEvent>(
            json,
            KafkaJsonSerializerOptions.Default
        );

        // Asserts callback
        createdEvent.Should().NotBeNull();
        createdEvent!.TransactionId.Should().Be(Guid.Parse("44444444-4444-4444-4444-444444444444"));
        createdEvent.SourceAccountId.Should().Be(TransactionMother.DefaultSourceAccountId);
        createdEvent.TargetAccountId.Should().Be(TransactionMother.DefaultTargetAccountId);
        createdEvent.TransferType.Should().Be(TransferType.External);
        createdEvent.Amount.Should().Be(1500.75m);
        createdEvent.Status.Should().Be(TransactionStatus.Pending);
        createdEvent.OccurredAtUtc.Should().Be(new DateTime(2026, 4, 20, 15, 0, 0, DateTimeKind.Utc));
    }
}

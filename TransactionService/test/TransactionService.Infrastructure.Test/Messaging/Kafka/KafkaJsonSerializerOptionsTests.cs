using System.Text.Json;
using FluentAssertions;
using TransactionService.Domain.Entities.Transaction.Enums;
using TransactionService.Domain.Entities.Transaction.Events;
using TransactionService.Infrastructure.Serialization;
using TransactionService.Test.Data.Mothers;

namespace TransactionService.Infrastructure.Test.Messaging.Kafka;

public sealed class KafkaJsonSerializerOptionsTests
{
    [Fact]
    public void Serialize_transaction_created_uses_camel_case_and_numeric_enums()
    {
        // Arrange
        var createdEvent = new TransactionCreatedEvent
        {
            TransactionId = Guid.Parse("44444444-4444-4444-4444-444444444444"),
            SourceAccountId = TransactionMother.DefaultSourceAccountId,
            TargetAccountId = TransactionMother.DefaultTargetAccountId,
            TransferType = TransferType.External,
            Amount = 1500.75m,
            Status = TransactionStatus.Pending,
            OccurredAtUtc = new DateTime(2026, 4, 20, 15, 0, 0, DateTimeKind.Utc),
        };

        // Act
        var json = JsonSerializer.Serialize(createdEvent, KafkaJsonSerializerOptions.Default);
        using var document = JsonDocument.Parse(json);

        // Asserts callback
        document.RootElement.GetProperty("transactionId").GetGuid().Should().Be(createdEvent.TransactionId);
        document.RootElement.GetProperty("sourceAccountId").GetGuid().Should().Be(createdEvent.SourceAccountId);
        document.RootElement.GetProperty("targetAccountId").GetGuid().Should().Be(createdEvent.TargetAccountId);
        document.RootElement.GetProperty("transferType").GetInt32().Should().Be((int)TransferType.External);
        document.RootElement.GetProperty("amount").GetDecimal().Should().Be(1500.75m);
        document.RootElement.GetProperty("status").GetInt32().Should().Be((int)TransactionStatus.Pending);
        document.RootElement.GetProperty("occurredAtUtc").GetDateTime().Should().Be(createdEvent.OccurredAtUtc);
    }

    [Fact]
    public void Deserialize_transaction_validated_reads_camel_case_and_numeric_status()
    {
        // Arrange
        const string json = """
            {
              "transactionId": "44444444-4444-4444-4444-444444444444",
              "status": 3,
              "rejectionReason": "Transaction amount cannot exceed: 2000"
            }
            """;

        // Act
        var validatedEvent = JsonSerializer.Deserialize<TransactionValidatedEvent>(
            json,
            KafkaJsonSerializerOptions.Default
        );

        // Asserts callback
        validatedEvent.Should().NotBeNull();
        validatedEvent!.TransactionId.Should().Be(Guid.Parse("44444444-4444-4444-4444-444444444444"));
        validatedEvent.Status.Should().Be(TransactionStatus.Rejected);
        validatedEvent.RejectionReason.Should().Be("Transaction amount cannot exceed: 2000");
    }
}

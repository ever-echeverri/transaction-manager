using System.Text.Json;
using Confluent.Kafka;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using TransactionService.Domain.Entities.Transaction.Enums;
using TransactionService.Domain.Entities.Transaction.Events;
using TransactionService.Infrastructure.Messaging.Kafka;
using TransactionService.Infrastructure.Messaging.Kafka.Publisher;
using TransactionService.Test.Data.Mothers;

namespace TransactionService.Infrastructure.Test.Messaging.Kafka.Publisher;

public sealed class KafkaEventPublisherTests
{
    private static KafkaOptions CreateOptions(string createdTopic) =>
        new()
        {
            BootstrapServers = "localhost:9092",
            GroupId = "test-group",
            Topics = new KafkaTopicsOptions
            {
                TransactionsCreated = createdTopic,
                TransactionsValidated = "transactions.validated",
            },
        };

    [Fact]
    public async Task Publish_transaction_created_sends_key_json_and_topic()
    {
        // Arrange
        var producerMock = Substitute.For<IProducer<string, string>>();
        var loggerMock = Substitute.For<ILogger<KafkaEventPublisher>>();
        var expectedEvent = new TransactionCreatedEvent
        {
            TransactionId = Guid.Parse("44444444-4444-4444-4444-444444444444"),
            SourceAccountId = TransactionMother.DefaultSourceAccountId,
            TargetAccountId = TransactionMother.DefaultTargetAccountId,
            TransferType = TransferType.External,
            Amount = 1500.75m,
            Status = TransactionStatus.Pending,
            OccurredAtUtc = new DateTime(2026, 4, 20, 15, 0, 0, DateTimeKind.Utc),
        };
        Message<string, string>? capturedMessage = null;
        producerMock
            .ProduceAsync(
                "transactions.created",
                Arg.Any<Message<string, string>>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(call =>
            {
                capturedMessage = call.ArgAt<Message<string, string>>(1);
                return Task.FromResult(
                    new DeliveryResult<string, string>
                    {
                        Topic = "transactions.created",
                        Partition = new Partition(0),
                        Offset = new Offset(3),
                        Message = capturedMessage,
                        Status = PersistenceStatus.Persisted,
                    }
                );
            });
        var publisher = new KafkaEventPublisher(
            producerMock,
            Options.Create(CreateOptions("transactions.created")),
            loggerMock
        );

        // Act
        await publisher.PublishTransactionCreatedAsync(expectedEvent, CancellationToken.None);

        // Asserts Mocks
        await producerMock
            .Received(1)
            .ProduceAsync(
                "transactions.created",
                Arg.Any<Message<string, string>>(),
                Arg.Any<CancellationToken>()
            );

        // Asserts callback
        capturedMessage.Should().NotBeNull();
        capturedMessage!.Key.Should().Be(expectedEvent.TransactionId.ToString());
        using var json = JsonDocument.Parse(capturedMessage.Value);
        json.RootElement.GetProperty("transactionId").GetGuid().Should().Be(expectedEvent.TransactionId);
        json.RootElement.GetProperty("sourceAccountId").GetGuid().Should().Be(expectedEvent.SourceAccountId);
        json.RootElement.GetProperty("targetAccountId").GetGuid().Should().Be(expectedEvent.TargetAccountId);
        json.RootElement.GetProperty("transferType").GetInt32().Should().Be((int)TransferType.External);
        json.RootElement.GetProperty("amount").GetDecimal().Should().Be(1500.75m);
        json.RootElement.GetProperty("status").GetInt32().Should().Be((int)TransactionStatus.Pending);
    }

    [Fact]
    public async Task Publish_transaction_created_throws_when_topic_is_not_configured()
    {
        // Arrange
        var producerMock = Substitute.For<IProducer<string, string>>();
        var loggerMock = Substitute.For<ILogger<KafkaEventPublisher>>();
        var publisher = new KafkaEventPublisher(
            producerMock,
            Options.Create(CreateOptions(string.Empty)),
            loggerMock
        );
        var expectedEvent = new TransactionCreatedEvent
        {
            TransactionId = Guid.NewGuid(),
            SourceAccountId = TransactionMother.DefaultSourceAccountId,
            TargetAccountId = TransactionMother.DefaultTargetAccountId,
            TransferType = TransferType.Internal,
            Amount = 100m,
            Status = TransactionStatus.Pending,
            OccurredAtUtc = TransactionMother.DefaultOccurredAtUtc,
        };

        // Act
        var exception = await Record.ExceptionAsync(
            () => publisher.PublishTransactionCreatedAsync(expectedEvent, CancellationToken.None)
        );

        // Asserts Mocks
        await producerMock
            .DidNotReceive()
            .ProduceAsync(
                Arg.Any<string>(),
                Arg.Any<Message<string, string>>(),
                Arg.Any<CancellationToken>()
            );

        // Asserts callback
        exception.Should()
            .BeOfType<InvalidOperationException>()
            .Which.Message.Should()
            .Be("Kafka:Topics:TransactionsCreated is not configured.");
    }
}

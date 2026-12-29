using System.Text.Json;
using Confluent.Kafka;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using AntiFraud.Worker.Domain.Entities.FraudAssessment.Events;
using AntiFraud.Worker.Domain.Entities.Transaction.Enums;
using AntiFraud.Worker.MessageBus.Kafka;
using AntiFraud.Worker.MessageBus.Kafka.Publisher;
using AntiFraud.Worker.Test.Data.Mothers;

namespace AntiFraud.Worker.Test.MessageBus.Kafka.Publisher;

public sealed class KafkaEventPublisherTests
{
    private static KafkaOptions CreateOptions(string validatedTopic) =>
        new()
        {
            BootstrapServers = "localhost:9092",
            GroupId = "test-group",
            Topics = new KafkaTopicsOptions
            {
                TransactionsCreated = "transactions.created",
                TransactionsValidated = validatedTopic,
            },
        };

    [Fact]
    public async Task Publish_transaction_validated_sends_key_json_and_topic()
    {
        // Arrange
        var producerMock = Substitute.For<IProducer<string, string>>();
        var loggerMock = Substitute.For<ILogger<KafkaEventPublisher>>();
        var options = CreateOptions("transactions.validated");
        var expectedEvent = new TransactionValidatedEvent
        {
            TransactionId = FraudAssessmentMother.DefaultTransactionId,
            Status = TransactionStatus.Rejected,
            RejectionReason = "Transaction amount cannot exceed: 2000",
        };
        Message<string, string>? capturedMessage = null;
        producerMock
            .ProduceAsync(
                "transactions.validated",
                Arg.Any<Message<string, string>>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(call =>
            {
                capturedMessage = call.ArgAt<Message<string, string>>(1);
                return Task.FromResult(
                    new DeliveryResult<string, string>
                    {
                        Topic = "transactions.validated",
                        Partition = new Partition(0),
                        Offset = new Offset(7),
                        Message = capturedMessage,
                        Status = PersistenceStatus.Persisted,
                    }
                );
            });
        var publisher = new KafkaEventPublisher(
            producerMock,
            Options.Create(options),
            loggerMock
        );

        // Act
        await publisher.PublishTransactionValidatedAsync(expectedEvent, CancellationToken.None);

        // Asserts Mocks
        await producerMock
            .Received(1)
            .ProduceAsync(
                "transactions.validated",
                Arg.Any<Message<string, string>>(),
                Arg.Any<CancellationToken>()
            );

        // Asserts callback
        capturedMessage.Should().NotBeNull();
        capturedMessage!.Key.Should().Be(FraudAssessmentMother.DefaultTransactionId.ToString());
        using var json = JsonDocument.Parse(capturedMessage.Value);
        json.RootElement.GetProperty("transactionId").GetGuid().Should().Be(FraudAssessmentMother.DefaultTransactionId);
        json.RootElement.GetProperty("status").GetInt32().Should().Be((int)TransactionStatus.Rejected);
        json.RootElement.GetProperty("rejectionReason").GetString().Should().Be("Transaction amount cannot exceed: 2000");
    }

    [Fact]
    public async Task Publish_transaction_validated_throws_when_topic_is_not_configured()
    {
        // Arrange
        var producerMock = Substitute.For<IProducer<string, string>>();
        var loggerMock = Substitute.For<ILogger<KafkaEventPublisher>>();
        var publisher = new KafkaEventPublisher(
            producerMock,
            Options.Create(CreateOptions(string.Empty)),
            loggerMock
        );
        var expectedEvent = new TransactionValidatedEvent
        {
            TransactionId = FraudAssessmentMother.DefaultTransactionId,
            Status = TransactionStatus.Approved,
        };

        // Act
        var exception = await Record.ExceptionAsync(
            () => publisher.PublishTransactionValidatedAsync(expectedEvent, CancellationToken.None)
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
            .Be("Kafka:Topics:TransactionsValidated is not configured.");
    }
}

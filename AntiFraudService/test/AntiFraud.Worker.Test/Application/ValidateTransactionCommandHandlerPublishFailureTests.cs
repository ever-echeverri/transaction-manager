using FluentAssertions;
using Microsoft.Extensions.Logging;
using NSubstitute;
using AntiFraud.Worker.Application.Features.Validate;
using AntiFraud.Worker.Domain.Entities.FraudAssessment;
using AntiFraud.Worker.Domain.Entities.FraudAssessment.Events;
using AntiFraud.Worker.Domain.Entities.Transaction.Enums;
using AntiFraud.Worker.Domain.Repositories;
using AntiFraud.Worker.Domain.Services.AntiFraud;
using AntiFraud.Worker.Domain.Services.Messaging;
using AntiFraud.Worker.Test.Data.Fakes;
using AntiFraud.Worker.Test.Data.Mothers;

namespace AntiFraud.Worker.Test.Application;

public sealed class ValidateTransactionCommandHandlerPublishFailureTests
{
    private static readonly DateTime Now = new(2026, 4, 20, 15, 30, 0, DateTimeKind.Utc);
    private static readonly Guid TransactionId = Guid.Parse("55555555-5555-4555-8555-555555555555");

    [Fact]
    public async Task Handle_when_publish_fails_logs_error_and_still_returns_validation_result()
    {
        // Arrange
        var assessmentRepositoryMock = Substitute.For<IFraudAssessmentRepository>();
        var unitOfWorkMock = Substitute.For<IUnitOfWork>();
        var publisherMock = Substitute.For<IEventPublisher>();
        var loggerMock = Substitute.For<ILogger<ValidateTransactionCommandHandler>>();
        var handler = new ValidateTransactionCommandHandler(
            assessmentRepositoryMock,
            unitOfWorkMock,
            new AntiFraudRuleService(),
            publisherMock,
            FixedTimeProvider.FromUtc(Now),
            loggerMock
        );
        assessmentRepositoryMock
            .ExistsAsync(TransactionId, Arg.Any<CancellationToken>())
            .Returns(false);
        assessmentRepositoryMock
            .GetDailyTotalAsync(
                Arg.Any<Guid>(),
                Arg.Any<TransferType>(),
                Arg.Any<DateTime>(),
                Arg.Any<DateTime>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(0m);
        publisherMock
            .PublishTransactionValidatedAsync(
                Arg.Any<TransactionValidatedEvent>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(Task.FromException(new InvalidOperationException("Kafka is unavailable")));
        var command = new ValidateTransactionCommand
        {
            TransactionId = TransactionId,
            SourceAccountId = TransactionMother.DefaultSourceAccountId,
            TargetAccountId = TransactionMother.DefaultTargetAccountId,
            TransferType = TransferType.Internal,
            Amount = 1000m,
            Status = TransactionStatus.Pending,
            OccurredAtUtc = TransactionMother.DefaultOccurredAtUtc,
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Asserts Mocks
        await assessmentRepositoryMock
            .Received(1)
            .ExistsAsync(TransactionId, Arg.Any<CancellationToken>());
        await assessmentRepositoryMock
            .Received(1)
            .AddAsync(Arg.Any<FraudAssessment>(), Arg.Any<CancellationToken>());
        await unitOfWorkMock
            .Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());
        await publisherMock
            .Received(1)
            .PublishTransactionValidatedAsync(
                Arg.Any<TransactionValidatedEvent>(),
                Arg.Any<CancellationToken>()
            );
        loggerMock
            .ReceivedCalls()
            .Should()
            .ContainSingle(call => call.GetMethodInfo().Name == "Log");

        // Asserts callback
        result.Skipped.Should().BeFalse();
        result.TransactionId.Should().Be(TransactionId);
        result.Status.Should().Be(TransactionStatus.Approved);
        result.RejectionReason.Should().BeNull();
    }
}
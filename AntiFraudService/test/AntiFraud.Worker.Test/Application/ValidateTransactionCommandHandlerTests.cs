using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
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

public sealed class ValidateTransactionCommandHandlerTests
{
    private static readonly DateTime Now = new(2026, 4, 20, 15, 30, 0, DateTimeKind.Utc);
    private static readonly Guid TransactionId = Guid.Parse("44444444-4444-4444-4444-444444444444");

    private readonly ValidateTransactionCommandHandler _handler;
    private readonly IFraudAssessmentRepository _assessmentRepositoryMock;
    private readonly IUnitOfWork _unitOfWorkMock;
    private readonly IEventPublisher _publisherMock;

    public ValidateTransactionCommandHandlerTests()
    {
        _assessmentRepositoryMock = Substitute.For<IFraudAssessmentRepository>();
        _unitOfWorkMock = Substitute.For<IUnitOfWork>();
        _publisherMock = Substitute.For<IEventPublisher>();
        _handler = new ValidateTransactionCommandHandler(
            _assessmentRepositoryMock,
            _unitOfWorkMock,
            new AntiFraudRuleService(),
            _publisherMock,
            FixedTimeProvider.FromUtc(Now),
            NullLogger<ValidateTransactionCommandHandler>.Instance
        );
    }

    [Fact]
    public async Task Handle_within_limits_approves_persists_assessment_and_publishes_validated_event()
    {
        // Arrange
        _assessmentRepositoryMock
            .ExistsAsync(TransactionId, Arg.Any<CancellationToken>())
            .Returns(false);
        _assessmentRepositoryMock
            .GetDailyTotalAsync(
                TransactionMother.DefaultSourceAccountId,
                TransferType.Internal,
                Arg.Any<DateTime>(),
                Arg.Any<DateTime>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(5000m);

        FraudAssessment? savedAssessment = null;
        _assessmentRepositoryMock
            .When(repository =>
                repository.AddAsync(Arg.Any<FraudAssessment>(), Arg.Any<CancellationToken>())
            )
            .Do(call => savedAssessment = call.ArgAt<FraudAssessment>(0));

        TransactionValidatedEvent? publishedEvent = null;
        _publisherMock
            .When(publisher =>
                publisher.PublishTransactionValidatedAsync(
                    Arg.Any<TransactionValidatedEvent>(),
                    Arg.Any<CancellationToken>()
                )
            )
            .Do(call => publishedEvent = call.ArgAt<TransactionValidatedEvent>(0));

        var command = BuildCommand(amount: 1000m);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Asserts Mocks
        await _assessmentRepositoryMock
            .Received(1)
            .ExistsAsync(TransactionId, Arg.Any<CancellationToken>());
        await _assessmentRepositoryMock
            .Received(1)
            .GetDailyTotalAsync(
                TransactionMother.DefaultSourceAccountId,
                TransferType.Internal,
                new DateTime(2026, 4, 20, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 4, 21, 0, 0, 0, DateTimeKind.Utc),
                Arg.Any<CancellationToken>()
            );
        await _assessmentRepositoryMock
            .Received(1)
            .AddAsync(savedAssessment!, Arg.Any<CancellationToken>());
        await _unitOfWorkMock
            .Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());
        await _publisherMock
            .Received(1)
            .PublishTransactionValidatedAsync(
                publishedEvent!,
                Arg.Any<CancellationToken>()
            );

        // Asserts callback
        result.Skipped.Should().BeFalse();
        result.Status.Should().Be(TransactionStatus.Approved);
        result.RejectionReason.Should().BeNull();

        savedAssessment.Should().NotBeNull();
        savedAssessment!.TransactionId.Should().Be(TransactionId);
        savedAssessment.SourceAccountId.Value.Should().Be(TransactionMother.DefaultSourceAccountId);
        savedAssessment.Amount.Value.Should().Be(1000m);
        savedAssessment.TransferType.Should().Be(TransferType.Internal);
        savedAssessment.Status.Should().Be(TransactionStatus.Approved);
        savedAssessment.RejectionReason.Should().BeNull();
        savedAssessment.OccurredAtUtc.Should().Be(TransactionMother.DefaultOccurredAtUtc);
        savedAssessment.EvaluatedAtUtc.Should().Be(Now);

        publishedEvent.Should().NotBeNull();
        publishedEvent!.TransactionId.Should().Be(TransactionId);
        publishedEvent.Status.Should().Be(TransactionStatus.Approved);
        publishedEvent.RejectionReason.Should().BeNull();
    }

    [Fact]
    public async Task Handle_above_individual_limit_rejects_with_individual_reason()
    {
        // Arrange
        _assessmentRepositoryMock
            .ExistsAsync(TransactionId, Arg.Any<CancellationToken>())
            .Returns(false);
        _assessmentRepositoryMock
            .GetDailyTotalAsync(
                Arg.Any<Guid>(),
                Arg.Any<TransferType>(),
                Arg.Any<DateTime>(),
                Arg.Any<DateTime>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(0m);

        FraudAssessment? savedAssessment = null;
        _assessmentRepositoryMock
            .When(repository =>
                repository.AddAsync(Arg.Any<FraudAssessment>(), Arg.Any<CancellationToken>())
            )
            .Do(call => savedAssessment = call.ArgAt<FraudAssessment>(0));

        var command = BuildCommand(amount: 2500m);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Asserts Mocks
        await _assessmentRepositoryMock
            .Received(1)
            .AddAsync(savedAssessment!, Arg.Any<CancellationToken>());
        await _unitOfWorkMock
            .Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());
        await _publisherMock
            .Received(1)
            .PublishTransactionValidatedAsync(
                Arg.Is<TransactionValidatedEvent>(validated =>
                    validated.Status == TransactionStatus.Rejected
                    && validated.RejectionReason == "Transaction amount cannot exceed: 2000"
                ),
                Arg.Any<CancellationToken>()
            );

        // Asserts callback
        result.Status.Should().Be(TransactionStatus.Rejected);
        result.RejectionReason.Should().Be("Transaction amount cannot exceed: 2000");
        savedAssessment.Should().NotBeNull();
        savedAssessment!.Status.Should().Be(TransactionStatus.Rejected);
        savedAssessment.RejectionReason.Should().Be("Transaction amount cannot exceed: 2000");
    }

    [Fact]
    public async Task Handle_above_daily_total_rejects_with_daily_reason()
    {
        // Arrange
        _assessmentRepositoryMock
            .ExistsAsync(TransactionId, Arg.Any<CancellationToken>())
            .Returns(false);
        _assessmentRepositoryMock
            .GetDailyTotalAsync(
                Arg.Any<Guid>(),
                Arg.Any<TransferType>(),
                Arg.Any<DateTime>(),
                Arg.Any<DateTime>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(19500m);
        var command = BuildCommand(amount: 1000m);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Asserts Mocks
        await _assessmentRepositoryMock
            .Received(1)
            .AddAsync(Arg.Any<FraudAssessment>(), Arg.Any<CancellationToken>());
        await _unitOfWorkMock
            .Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());
        await _publisherMock
            .Received(1)
            .PublishTransactionValidatedAsync(
                Arg.Is<TransactionValidatedEvent>(validated =>
                    validated.Status == TransactionStatus.Rejected
                    && validated.RejectionReason
                        == "Total transactions for the day cannot exceed 20000"
                ),
                Arg.Any<CancellationToken>()
            );

        // Asserts callback
        result.Status.Should().Be(TransactionStatus.Rejected);
        result.RejectionReason.Should().Be("Total transactions for the day cannot exceed 20000");
    }

    [Fact]
    public async Task Handle_when_both_limits_are_exceeded_combines_reasons_in_order()
    {
        // Arrange
        _assessmentRepositoryMock
            .ExistsAsync(TransactionId, Arg.Any<CancellationToken>())
            .Returns(false);
        _assessmentRepositoryMock
            .GetDailyTotalAsync(
                Arg.Any<Guid>(),
                Arg.Any<TransferType>(),
                Arg.Any<DateTime>(),
                Arg.Any<DateTime>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(19000m);

        FraudAssessment? savedAssessment = null;
        _assessmentRepositoryMock
            .When(repository =>
                repository.AddAsync(Arg.Any<FraudAssessment>(), Arg.Any<CancellationToken>())
            )
            .Do(call => savedAssessment = call.ArgAt<FraudAssessment>(0));

        var command = BuildCommand(amount: 2500m);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Asserts Mocks
        await _assessmentRepositoryMock
            .Received(1)
            .AddAsync(savedAssessment!, Arg.Any<CancellationToken>());
        await _unitOfWorkMock
            .Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());

        // Asserts callback
        const string expectedReason =
            "Transaction amount cannot exceed: 2000, Total transactions for the day cannot exceed 20000";
        result.Status.Should().Be(TransactionStatus.Rejected);
        result.RejectionReason.Should().Be(expectedReason);
        savedAssessment.Should().NotBeNull();
        savedAssessment!.RejectionReason.Should().Be(expectedReason);
    }

    [Fact]
    public async Task Handle_external_above_individual_limit_rejects_with_external_reason()
    {
        // Arrange
        _assessmentRepositoryMock
            .ExistsAsync(TransactionId, Arg.Any<CancellationToken>())
            .Returns(false);
        _assessmentRepositoryMock
            .GetDailyTotalAsync(
                TransactionMother.DefaultSourceAccountId,
                TransferType.External,
                Arg.Any<DateTime>(),
                Arg.Any<DateTime>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(0m);

        FraudAssessment? savedAssessment = null;
        _assessmentRepositoryMock
            .When(repository =>
                repository.AddAsync(Arg.Any<FraudAssessment>(), Arg.Any<CancellationToken>())
            )
            .Do(call => savedAssessment = call.ArgAt<FraudAssessment>(0));

        var command = BuildCommand(amount: 1500m, transferType: TransferType.External);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Asserts Mocks
        await _assessmentRepositoryMock
            .Received(1)
            .GetDailyTotalAsync(
                TransactionMother.DefaultSourceAccountId,
                TransferType.External,
                Arg.Any<DateTime>(),
                Arg.Any<DateTime>(),
                Arg.Any<CancellationToken>()
            );
        await _assessmentRepositoryMock
            .Received(1)
            .AddAsync(savedAssessment!, Arg.Any<CancellationToken>());

        // Asserts callback
        result.Status.Should().Be(TransactionStatus.Rejected);
        result.RejectionReason.Should().Be("Transaction amount cannot exceed: 1000");
        savedAssessment.Should().NotBeNull();
        savedAssessment!.TransferType.Should().Be(TransferType.External);
        savedAssessment.Amount.Value.Should().Be(1500m);
        savedAssessment.RejectionReason.Should().Be("Transaction amount cannot exceed: 1000");
    }

    [Fact]
    public async Task Handle_when_assessment_already_exists_skips_without_persisting_or_publishing()
    {
        // Arrange
        _assessmentRepositoryMock
            .ExistsAsync(TransactionId, Arg.Any<CancellationToken>())
            .Returns(true);
        var command = BuildCommand(amount: 1000m);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Asserts Mocks
        await _assessmentRepositoryMock
            .Received(1)
            .ExistsAsync(TransactionId, Arg.Any<CancellationToken>());
        await _assessmentRepositoryMock
            .DidNotReceive()
            .GetDailyTotalAsync(
                Arg.Any<Guid>(),
                Arg.Any<TransferType>(),
                Arg.Any<DateTime>(),
                Arg.Any<DateTime>(),
                Arg.Any<CancellationToken>()
            );
        await _assessmentRepositoryMock
            .DidNotReceive()
            .AddAsync(Arg.Any<FraudAssessment>(), Arg.Any<CancellationToken>());
        await _unitOfWorkMock
            .DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());
        await _publisherMock
            .DidNotReceive()
            .PublishTransactionValidatedAsync(
                Arg.Any<TransactionValidatedEvent>(),
                Arg.Any<CancellationToken>()
            );

        // Asserts callback
        result.Skipped.Should().BeTrue();
    }

    private static ValidateTransactionCommand BuildCommand(
        decimal amount,
        TransferType transferType = TransferType.Internal
    ) =>
        new()
        {
            TransactionId = TransactionId,
            SourceAccountId = TransactionMother.DefaultSourceAccountId,
            TargetAccountId = TransactionMother.DefaultTargetAccountId,
            TransferType = transferType,
            Amount = amount,
            Status = TransactionStatus.Pending,
            OccurredAtUtc = TransactionMother.DefaultOccurredAtUtc,
        };
}

using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using TransactionService.Application.Features.Transactions.Create;
using TransactionService.Domain.Entities.Transaction;
using TransactionService.Domain.Entities.Transaction.Enums;
using TransactionService.Domain.Entities.Transaction.Events;
using TransactionService.Domain.Repositories;
using TransactionService.Domain.Services.Messaging;
using TransactionService.Test.Data.Fakes;
using TransactionService.Test.Data.Mothers;

namespace TransactionService.Application.Test.Features.Transactions.Create;

public sealed class CreateTransactionCommandHandlerTests
{
    private static readonly DateTime Now = new(2026, 4, 20, 15, 0, 0, DateTimeKind.Utc);

    private readonly CreateTransactionCommandHandler _handler;
    private readonly ITransactionRepository _repositoryMock;
    private readonly IUnitOfWork _unitOfWorkMock;
    private readonly IEventPublisher _publisherMock;

    public CreateTransactionCommandHandlerTests()
    {
        _repositoryMock = Substitute.For<ITransactionRepository>();
        _unitOfWorkMock = Substitute.For<IUnitOfWork>();
        _publisherMock = Substitute.For<IEventPublisher>();
        _handler = new CreateTransactionCommandHandler(
            _repositoryMock,
            _unitOfWorkMock,
            _publisherMock,
            FixedTimeProvider.FromUtc(Now),
            NullLogger<CreateTransactionCommandHandler>.Instance
        );
    }

    [Fact]
    public async Task Handle_valid_command_persists_transaction_and_publishes_created_event()
    {
        // Arrange
        var command = new CreateTransactionCommand
        {
            SourceAccountId = TransactionMother.DefaultSourceAccountId,
            TargetAccountId = TransactionMother.DefaultTargetAccountId,
            TransferType = TransferType.External,
            Amount = 250m,
        };

        Transaction? savedTransaction = null;
        _repositoryMock
            .When(repository =>
                repository.AddAsync(Arg.Any<Transaction>(), Arg.Any<CancellationToken>())
            )
            .Do(call => savedTransaction = call.ArgAt<Transaction>(0));

        TransactionCreatedEvent? publishedEvent = null;
        _publisherMock
            .When(publisher =>
                publisher.PublishTransactionCreatedAsync(
                    Arg.Any<TransactionCreatedEvent>(),
                    Arg.Any<CancellationToken>()
                )
            )
            .Do(call => publishedEvent = call.ArgAt<TransactionCreatedEvent>(0));

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Asserts Mocks
        await _repositoryMock
            .Received(1)
            .AddAsync(savedTransaction!, Arg.Any<CancellationToken>());
        await _unitOfWorkMock
            .Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());
        await _publisherMock
            .Received(1)
            .PublishTransactionCreatedAsync(
                publishedEvent!,
                Arg.Any<CancellationToken>()
            );

        // Asserts callback
        savedTransaction.Should().NotBeNull();
        savedTransaction!.Status.Should().Be(TransactionStatus.Pending);
        savedTransaction.CreatedAtUtc.Should().Be(Now);

        publishedEvent.Should().NotBeNull();
        publishedEvent!.TransactionId.Should().Be(savedTransaction.Id);
        publishedEvent.SourceAccountId.Should().Be(TransactionMother.DefaultSourceAccountId);
        publishedEvent.TargetAccountId.Should().Be(TransactionMother.DefaultTargetAccountId);
        publishedEvent.TransferType.Should().Be(TransferType.External);
        publishedEvent.Amount.Should().Be(250m);
        publishedEvent.Status.Should().Be(TransactionStatus.Pending);
        publishedEvent.OccurredAtUtc.Should().Be(Now);

        result.Id.Should().Be(savedTransaction.Id);
        result.Amount.Should().Be(250m);
        result.TransferType.Should().Be(TransferType.External);
        result.Status.Should().Be(TransactionStatus.Pending);
        result.RejectionReason.Should().BeNull();
    }

    [Fact]
    public async Task Handle_when_kafka_publish_fails_still_returns_created_transaction()
    {
        // Arrange
        var command = new CreateTransactionCommand
        {
            SourceAccountId = TransactionMother.DefaultSourceAccountId,
            TargetAccountId = TransactionMother.DefaultTargetAccountId,
            TransferType = TransferType.Internal,
            Amount = 50m,
        };

        _publisherMock
            .PublishTransactionCreatedAsync(
                Arg.Any<TransactionCreatedEvent>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(Task.FromException(new InvalidOperationException("Kafka is unavailable")));

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Asserts Mocks
        await _repositoryMock
            .Received(1)
            .AddAsync(Arg.Any<Transaction>(), Arg.Any<CancellationToken>());
        await _unitOfWorkMock
            .Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());
        await _publisherMock
            .Received(1)
            .PublishTransactionCreatedAsync(
                Arg.Any<TransactionCreatedEvent>(),
                Arg.Any<CancellationToken>()
            );

        // Asserts callback
        result.Id.Should().NotBe(Guid.Empty);
        result.Status.Should().Be(TransactionStatus.Pending);
        result.Amount.Should().Be(50m);
    }
}

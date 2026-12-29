using FluentAssertions;
using NSubstitute;
using TransactionService.Application.Features.Transactions.UpdateStatus;
using TransactionService.Domain.Entities.Transaction;
using TransactionService.Domain.Entities.Transaction.Enums;
using TransactionService.Domain.Entities.Transaction.Exceptions;
using TransactionService.Domain.Repositories;
using TransactionService.Test.Data.Fakes;
using TransactionService.Test.Data.Mothers;

namespace TransactionService.Application.Test.Features.Transactions.UpdateStatus;

public sealed class UpdateTransactionStatusCommandHandlerTests
{
    private static readonly DateTime Now = new(2026, 4, 20, 16, 0, 0, DateTimeKind.Utc);

    private readonly UpdateTransactionStatusCommandHandler _handler;
    private readonly ITransactionRepository _repositoryMock;
    private readonly IUnitOfWork _unitOfWorkMock;

    public UpdateTransactionStatusCommandHandlerTests()
    {
        _repositoryMock = Substitute.For<ITransactionRepository>();
        _unitOfWorkMock = Substitute.For<IUnitOfWork>();
        _handler = new UpdateTransactionStatusCommandHandler(
            _repositoryMock,
            _unitOfWorkMock,
            FixedTimeProvider.FromUtc(Now)
        );
    }

    [Fact]
    public async Task Handle_existing_transaction_updates_status_and_saves()
    {
        // Arrange
        var transaction = TransactionMother.Create();
        var command = new UpdateTransactionStatusCommand
        {
            TransactionId = transaction.Id,
            Status = TransactionStatus.Approved,
        };
        _repositoryMock
            .GetByIdAsync(transaction.Id, Arg.Any<CancellationToken>())
            .Returns(transaction);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Asserts Mocks
        await _repositoryMock
            .Received(1)
            .GetByIdAsync(transaction.Id, Arg.Any<CancellationToken>());
        await _unitOfWorkMock
            .Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());

        // Asserts callback
        transaction.Status.Should().Be(TransactionStatus.Approved);
        transaction.RejectionReason.Should().BeNull();
        transaction.UpdatedAtUtc.Should().Be(Now);
        result.Status.Should().Be(TransactionStatus.Approved);
        result.RejectionReason.Should().BeNull();
    }

    [Fact]
    public async Task Handle_rejected_command_stores_rejection_reason()
    {
        // Arrange
        var transaction = TransactionMother.Create();
        var command = new UpdateTransactionStatusCommand
        {
            TransactionId = transaction.Id,
            Status = TransactionStatus.Rejected,
            RejectionReason = "Transaction amount cannot exceed: 2000",
        };
        _repositoryMock
            .GetByIdAsync(transaction.Id, Arg.Any<CancellationToken>())
            .Returns(transaction);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Asserts Mocks
        await _repositoryMock
            .Received(1)
            .GetByIdAsync(transaction.Id, Arg.Any<CancellationToken>());
        await _unitOfWorkMock
            .Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());

        // Asserts callback
        transaction.Status.Should().Be(TransactionStatus.Rejected);
        transaction.RejectionReason.Should().Be("Transaction amount cannot exceed: 2000");
        result.Status.Should().Be(TransactionStatus.Rejected);
        result.RejectionReason.Should().Be("Transaction amount cannot exceed: 2000");
    }

    [Fact]
    public async Task Handle_missing_transaction_throws_transaction_not_found()
    {
        // Arrange
        var transactionId = Guid.NewGuid();
        var command = new UpdateTransactionStatusCommand
        {
            TransactionId = transactionId,
            Status = TransactionStatus.Approved,
        };
        _repositoryMock
            .GetByIdAsync(transactionId, Arg.Any<CancellationToken>())
            .Returns((Transaction?)null);

        // Act
        var exception = await Record.ExceptionAsync(
            () => _handler.Handle(command, CancellationToken.None)
        );

        // Asserts Mocks
        await _repositoryMock
            .Received(1)
            .GetByIdAsync(transactionId, Arg.Any<CancellationToken>());
        await _unitOfWorkMock
            .DidNotReceive()
            .SaveChangesAsync(Arg.Any<CancellationToken>());

        // Asserts callback
        exception.Should().BeOfType<TransactionNotFoundException>();
    }
}

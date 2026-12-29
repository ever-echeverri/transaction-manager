using FluentAssertions;
using NSubstitute;
using TransactionService.Application.Features.Transactions.GetById;
using TransactionService.Domain.Entities.Transaction;
using TransactionService.Domain.Repositories;
using TransactionService.Test.Data.Mothers;

namespace TransactionService.Application.Test.Features.Transactions.GetById;

public sealed class GetTransactionByIdQueryHandlerTests
{
    private readonly GetTransactionByIdQueryHandler _handler;
    private readonly ITransactionRepository _repositoryMock;

    public GetTransactionByIdQueryHandlerTests()
    {
        _repositoryMock = Substitute.For<ITransactionRepository>();
        _handler = new GetTransactionByIdQueryHandler(_repositoryMock);
    }

    [Fact]
    public async Task Handle_existing_transaction_returns_mapped_dto()
    {
        // Arrange
        var transaction = TransactionMother.Create(amount: 75m);
        var query = new GetTransactionByIdQuery { Id = transaction.Id };
        _repositoryMock
            .GetByIdAsync(transaction.Id, Arg.Any<CancellationToken>())
            .Returns(transaction);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Asserts Mocks
        await _repositoryMock
            .Received(1)
            .GetByIdAsync(transaction.Id, Arg.Any<CancellationToken>());

        // Asserts callback
        result.Should().NotBeNull();
        result!.Id.Should().Be(transaction.Id);
        result.SourceAccountId.Should().Be(TransactionMother.DefaultSourceAccountId);
        result.TargetAccountId.Should().Be(TransactionMother.DefaultTargetAccountId);
        result.Amount.Should().Be(75m);
    }

    [Fact]
    public async Task Handle_missing_transaction_returns_null()
    {
        // Arrange
        var query = new GetTransactionByIdQuery { Id = Guid.NewGuid() };
        _repositoryMock
            .GetByIdAsync(query.Id, Arg.Any<CancellationToken>())
            .Returns((Transaction?)null);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Asserts Mocks
        await _repositoryMock
            .Received(1)
            .GetByIdAsync(query.Id, Arg.Any<CancellationToken>());

        // Asserts callback
        result.Should().BeNull();
    }
}

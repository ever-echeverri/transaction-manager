using FluentAssertions;
using NSubstitute;
using TransactionService.Application.Features.Transactions.List;
using TransactionService.Domain.Entities.Transaction;
using TransactionService.Domain.Entities.Transaction.Enums;
using TransactionService.Domain.Repositories;
using TransactionService.Test.Data.Mothers;

namespace TransactionService.Application.Test.Features.Transactions.List;

public sealed class ListTransactionsQueryHandlerTests
{
    private readonly ListTransactionsQueryHandler _handler;
    private readonly ITransactionRepository _repositoryMock;

    public ListTransactionsQueryHandlerTests()
    {
        _repositoryMock = Substitute.For<ITransactionRepository>();
        _handler = new ListTransactionsQueryHandler(_repositoryMock);
    }

    [Fact]
    public async Task Handle_normalizes_paging_and_maps_repository_result()
    {
        // Arrange
        var items = new List<Transaction>
        {
            TransactionMother.Create(amount: 10m),
            TransactionMother.Create(amount: 20m),
        };
        var query = new ListTransactionsQuery
        {
            Page = 0,
            PageSize = 500,
            SearchTerm = "  abc  ",
            Status = TransactionStatus.Pending,
            SortBy = "AMOUNT",
            SortOrder = "ASC",
        };
        _repositoryMock
            .ListAsync(
                Arg.Any<int>(),
                Arg.Any<int>(),
                Arg.Any<string?>(),
                Arg.Any<TransactionStatus?>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(
                Task.FromResult<(IReadOnlyList<Transaction> Items, int TotalCount)>(
                    (items, 250)
                )
            );

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Asserts Mocks
        await _repositoryMock
            .Received(1)
            .ListAsync(
                1,
                100,
                "abc",
                TransactionStatus.Pending,
                "amount",
                "asc",
                Arg.Any<CancellationToken>()
            );

        // Asserts callback
        result.Page.Should().Be(1);
        result.PageSize.Should().Be(100);
        result.TotalCount.Should().Be(250);
        result.TotalPages.Should().Be(3);
        result.Items.Should().HaveCount(2);
        result.Items[0].Amount.Should().Be(10m);
    }

    [Fact]
    public async Task Handle_unknown_sort_and_blank_search_use_defaults()
    {
        // Arrange
        var query = new ListTransactionsQuery
        {
            Page = 2,
            PageSize = 0,
            SearchTerm = "   ",
            SortBy = "unknownField",
            SortOrder = "sideways",
        };
        _repositoryMock
            .ListAsync(
                Arg.Any<int>(),
                Arg.Any<int>(),
                Arg.Any<string?>(),
                Arg.Any<TransactionStatus?>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(
                Task.FromResult<(IReadOnlyList<Transaction> Items, int TotalCount)>(
                    (Array.Empty<Transaction>(), 0)
                )
            );

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Asserts Mocks
        await _repositoryMock
            .Received(1)
            .ListAsync(
                2,
                10,
                null,
                null,
                "createdAtUtc",
                "desc",
                Arg.Any<CancellationToken>()
            );

        // Asserts callback
        result.Page.Should().Be(2);
        result.PageSize.Should().Be(10);
        result.TotalPages.Should().Be(0);
        result.Items.Should().BeEmpty();
    }
}

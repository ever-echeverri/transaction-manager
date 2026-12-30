using FluentAssertions;
using NSubstitute;
using TransactionService.Application.Features.Transactions.List;
using TransactionService.Domain.Entities.Transaction;
using TransactionService.Domain.Entities.Transaction.Enums;
using TransactionService.Domain.Repositories;

namespace TransactionService.Application.Test.Features.Transactions.List;

public sealed class ListTransactionsQueryHandlerDefaultsTests
{
    [Fact]
    public async Task Handle_blank_sort_by_and_null_sort_order_use_defaults()
    {
        // Arrange
        var repositoryMock = Substitute.For<ITransactionRepository>();
        var handler = new ListTransactionsQueryHandler(repositoryMock);
        var query = new ListTransactionsQuery
        {
            Page = 1,
            PageSize = 10,
            SearchTerm = null,
            SortBy = "   ",
            SortOrder = null,
        };
        repositoryMock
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
        var result = await handler.Handle(query, CancellationToken.None);

        // Asserts Mocks
        await repositoryMock
            .Received(1)
            .ListAsync(
                1,
                10,
                null,
                null,
                "createdAtUtc",
                "desc",
                Arg.Any<CancellationToken>()
            );

        // Asserts callback
        result.Page.Should().Be(1);
        result.PageSize.Should().Be(10);
        result.TotalPages.Should().Be(0);
    }
}
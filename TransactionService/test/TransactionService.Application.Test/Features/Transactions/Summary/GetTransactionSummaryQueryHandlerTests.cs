using FluentAssertions;
using NSubstitute;
using TransactionService.Application.Features.Transactions.Summary;
using TransactionService.Domain.Repositories;

namespace TransactionService.Application.Test.Features.Transactions.Summary;

public sealed class GetTransactionSummaryQueryHandlerTests
{
    private readonly GetTransactionSummaryQueryHandler _handler;
    private readonly ITransactionRepository _repositoryMock;

    public GetTransactionSummaryQueryHandlerTests()
    {
        _repositoryMock = Substitute.For<ITransactionRepository>();
        _handler = new GetTransactionSummaryQueryHandler(_repositoryMock);
    }

    [Fact]
    public async Task Handle_maps_repository_summary()
    {
        // Arrange
        var query = new GetTransactionSummaryQuery();
        _repositoryMock
            .GetSummaryAsync(Arg.Any<CancellationToken>())
            .Returns(
                new TransactionSummary
                {
                    TotalCount = 10,
                    PendingCount = 2,
                    ApprovedCount = 5,
                    RejectedCount = 3,
                    TotalAmount = 12345.67m,
                    PendingAmount = 1500m,
                    ApprovedAmount = 8000m,
                    RejectedAmount = 2845.67m,
                }
            );

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Asserts Mocks
        await _repositoryMock.Received(1).GetSummaryAsync(Arg.Any<CancellationToken>());

        // Asserts callback
        result.TotalCount.Should().Be(10);
        result.PendingCount.Should().Be(2);
        result.ApprovedCount.Should().Be(5);
        result.RejectedCount.Should().Be(3);
        result.TotalAmount.Should().Be(12345.67m);
        result.PendingAmount.Should().Be(1500m);
        result.ApprovedAmount.Should().Be(8000m);
        result.RejectedAmount.Should().Be(2845.67m);
    }
}

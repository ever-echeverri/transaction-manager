using FluentAssertions;
using TransactionService.Domain.Repositories;

namespace TransactionService.Domain.Test.Repositories;

public sealed class TransactionSummaryTests
{
    [Fact]
    public void TransactionSummary_keeps_all_values()
    {
        // Arrange
        var summary = new TransactionSummary
        {
            TotalCount = 4,
            PendingCount = 1,
            ApprovedCount = 2,
            RejectedCount = 1,
            TotalAmount = 3500m,
            PendingAmount = 1000m,
            ApprovedAmount = 2000m,
            RejectedAmount = 500m,
        };

        // Act
        var totalAmount = summary.TotalAmount;

        // Asserts callback
        summary.TotalCount.Should().Be(4);
        summary.PendingCount.Should().Be(1);
        summary.ApprovedCount.Should().Be(2);
        summary.RejectedCount.Should().Be(1);
        totalAmount.Should().Be(3500m);
        summary.PendingAmount.Should().Be(1000m);
        summary.ApprovedAmount.Should().Be(2000m);
        summary.RejectedAmount.Should().Be(500m);
    }
}
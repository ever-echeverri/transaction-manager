using FluentAssertions;
using AntiFraud.Worker.Domain.Entities.Transaction.Enums;
using AntiFraud.Worker.Domain.Services.AntiFraud;

namespace AntiFraud.Worker.Test.Domain;

public sealed class AntiFraudRuleServiceTests
{
    private readonly AntiFraudRuleService _service = new();

    [Fact]
    public void Evaluate_within_limits_approves()
    {
        // Arrange
        const decimal amount = 1000m;
        const decimal dailyTotal = 5000m;

        // Act
        var result = _service.Evaluate(amount, dailyTotal);

        // Asserts callback
        result.Status.Should().Be(TransactionStatus.Approved);
        result.IsApproved.Should().BeTrue();
        result.RejectionReason.Should().BeNull();
    }

    [Fact]
    public void Evaluate_at_exact_limits_approves()
    {
        // Arrange
        const decimal amount = 2000m;
        const decimal dailyTotal = 18000m;

        // Act
        var result = _service.Evaluate(amount, dailyTotal);

        // Asserts callback
        result.Status.Should().Be(TransactionStatus.Approved);
        result.RejectionReason.Should().BeNull();
    }

    [Fact]
    public void Evaluate_above_individual_limit_rejects_with_individual_reason()
    {
        // Arrange
        const decimal amount = 2000.01m;
        const decimal dailyTotal = 0m;

        // Act
        var result = _service.Evaluate(amount, dailyTotal);

        // Asserts callback
        result.Status.Should().Be(TransactionStatus.Rejected);
        result.RejectionReason.Should().Be("Transaction amount cannot exceed: 2000");
    }

    [Fact]
    public void Evaluate_above_daily_total_limit_rejects_with_daily_reason()
    {
        // Arrange
        const decimal amount = 1000m;
        const decimal dailyTotal = 19001m;

        // Act
        var result = _service.Evaluate(amount, dailyTotal);

        // Asserts callback
        result.Status.Should().Be(TransactionStatus.Rejected);
        result.RejectionReason.Should().Be("Total transactions for the day cannot exceed 20000");
    }

    [Fact]
    public void Evaluate_when_both_limits_are_exceeded_combines_reasons_in_order()
    {
        // Arrange
        const decimal amount = 2500m;
        const decimal dailyTotal = 19000m;

        // Act
        var result = _service.Evaluate(amount, dailyTotal);

        // Asserts callback
        result.Status.Should().Be(TransactionStatus.Rejected);
        result.RejectionReason.Should()
            .Be(
                "Transaction amount cannot exceed: 2000, Total transactions for the day cannot exceed 20000"
            );
    }
}

using FluentAssertions;
using AntiFraud.Worker.Domain.Entities.Transaction.Enums;
using AntiFraud.Worker.Domain.Services.AntiFraud;
using AntiFraud.Worker.Domain.SharedKernel;

namespace AntiFraud.Worker.Test.Domain;

public sealed class AntiFraudRuleServiceTests
{
    private readonly AntiFraudRuleService _service = new();

    [Fact]
    public void Evaluate_internal_within_limits_approves()
    {
        // Arrange
        const decimal amount = 1000m;
        const decimal dailyTotal = 5000m;

        // Act
        var result = _service.Evaluate(amount, dailyTotal, TransferType.Internal);

        // Asserts callback
        result.Status.Should().Be(TransactionStatus.Approved);
        result.IsApproved.Should().BeTrue();
        result.RejectionReason.Should().BeNull();
    }

    [Fact]
    public void Evaluate_internal_at_exact_limits_approves()
    {
        // Arrange
        const decimal amount = 2000m;
        const decimal dailyTotal = 18000m;

        // Act
        var result = _service.Evaluate(amount, dailyTotal, TransferType.Internal);

        // Asserts callback
        result.Status.Should().Be(TransactionStatus.Approved);
        result.RejectionReason.Should().BeNull();
    }

    [Fact]
    public void Evaluate_internal_above_individual_limit_rejects_with_individual_reason()
    {
        // Arrange
        const decimal amount = 2000.01m;
        const decimal dailyTotal = 0m;

        // Act
        var result = _service.Evaluate(amount, dailyTotal, TransferType.Internal);

        // Asserts callback
        result.Status.Should().Be(TransactionStatus.Rejected);
        result.RejectionReason.Should().Be("Transaction amount cannot exceed: 2000");
    }

    [Fact]
    public void Evaluate_internal_above_daily_total_limit_rejects_with_daily_reason()
    {
        // Arrange
        const decimal amount = 1000m;
        const decimal dailyTotal = 19001m;

        // Act
        var result = _service.Evaluate(amount, dailyTotal, TransferType.Internal);

        // Asserts callback
        result.Status.Should().Be(TransactionStatus.Rejected);
        result.RejectionReason.Should().Be("Total transactions for the day cannot exceed 20000");
    }

    [Fact]
    public void Evaluate_internal_when_both_limits_are_exceeded_combines_reasons_in_order()
    {
        // Arrange
        const decimal amount = 2500m;
        const decimal dailyTotal = 19000m;

        // Act
        var result = _service.Evaluate(amount, dailyTotal, TransferType.Internal);

        // Asserts callback
        result.Status.Should().Be(TransactionStatus.Rejected);
        result.RejectionReason.Should()
            .Be(
                "Transaction amount cannot exceed: 2000, Total transactions for the day cannot exceed 20000"
            );
    }

    [Fact]
    public void Evaluate_external_within_limits_approves()
    {
        // Arrange
        const decimal amount = 1000m;
        const decimal dailyTotal = 5000m;

        // Act
        var result = _service.Evaluate(amount, dailyTotal, TransferType.External);

        // Asserts callback
        result.Status.Should().Be(TransactionStatus.Approved);
        result.IsApproved.Should().BeTrue();
        result.RejectionReason.Should().BeNull();
    }

    [Fact]
    public void Evaluate_external_at_exact_limits_approves()
    {
        // Arrange
        const decimal amount = 1000m;
        const decimal dailyTotal = 9000m;

        // Act
        var result = _service.Evaluate(amount, dailyTotal, TransferType.External);

        // Asserts callback
        result.Status.Should().Be(TransactionStatus.Approved);
        result.RejectionReason.Should().BeNull();
    }

    [Fact]
    public void Evaluate_external_above_individual_limit_rejects_with_external_reason()
    {
        // Arrange
        const decimal amount = 1000.01m;
        const decimal dailyTotal = 0m;

        // Act
        var result = _service.Evaluate(amount, dailyTotal, TransferType.External);

        // Asserts callback
        result.Status.Should().Be(TransactionStatus.Rejected);
        result.RejectionReason.Should().Be("Transaction amount cannot exceed: 1000");
    }

    [Fact]
    public void Evaluate_external_above_daily_total_limit_rejects_with_external_daily_reason()
    {
        // Arrange
        const decimal amount = 1000m;
        const decimal dailyTotal = 9500m;

        // Act
        var result = _service.Evaluate(amount, dailyTotal, TransferType.External);

        // Asserts callback
        result.Status.Should().Be(TransactionStatus.Rejected);
        result.RejectionReason.Should().Be("Total transactions for the day cannot exceed 10000");
    }

    [Fact]
    public void Evaluate_external_when_both_limits_are_exceeded_combines_reasons_in_order()
    {
        // Arrange
        const decimal amount = 1500m;
        const decimal dailyTotal = 9000m;

        // Act
        var result = _service.Evaluate(amount, dailyTotal, TransferType.External);

        // Asserts callback
        result.Status.Should().Be(TransactionStatus.Rejected);
        result.RejectionReason.Should()
            .Be(
                "Transaction amount cannot exceed: 1000, Total transactions for the day cannot exceed 10000"
            );
    }

    [Fact]
    public void Evaluate_with_undefined_transfer_type_throws_domain_exception()
    {
        // Arrange
        var transferType = (TransferType)99;

        // Act
        var exception = Record.Exception(() => _service.Evaluate(100m, 0m, transferType));

        // Asserts callback
        exception.Should()
            .BeOfType<DomainException>()
            .Which.Message.Should()
            .Be("Transfer type is not valid.");
    }
}

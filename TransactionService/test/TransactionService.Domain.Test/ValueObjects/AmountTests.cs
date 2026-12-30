using FluentAssertions;
using TransactionService.Domain.Entities.Transaction.ValueObjects;
using TransactionService.Domain.SharedKernel;

namespace TransactionService.Domain.Test.ValueObjects;

public sealed class AmountTests
{
    [Fact]
    public void Create_with_positive_value_returns_amount_with_value()
    {
        // Arrange
        const decimal value = 1500.75m;

        // Act
        var amount = Amount.Create(value);

        // Asserts callback
        amount.Value.Should().Be(value);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-0.01)]
    [InlineData(-10)]
    public void Create_with_non_positive_value_throws_domain_exception(decimal value)
    {
        // Arrange
        var invalidValue = value;

        // Act
        var exception = Record.Exception(() => Amount.Create(invalidValue));

        // Asserts callback
        exception.Should()
            .BeOfType<DomainException>()
            .Which.Message.Should()
            .Be("Transaction amount must be greater than zero.");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(250.50)]
    public void From_creates_amount_without_validation(decimal value)
    {
        // Arrange
        var expected = value;

        // Act
        var amount = Amount.From(expected);

        // Asserts callback
        amount.Value.Should().Be(expected);
    }

    [Fact]
    public void Equals_returns_true_for_same_value_and_false_for_null_or_different_value()
    {
        // Arrange
        var amount = Amount.Create(10m);
        var sameValue = Amount.Create(10m);
        var differentValue = Amount.Create(20m);

        // Act
        var equalsSame = amount.Equals(sameValue);
        var equalsDifferent = amount.Equals(differentValue);
        var equalsNull = amount.Equals((Amount?)null);

        // Asserts callback
        equalsSame.Should().BeTrue();
        equalsDifferent.Should().BeFalse();
        equalsNull.Should().BeFalse();
    }

    [Fact]
    public void Equals_object_returns_true_only_for_amount_with_same_value()
    {
        // Arrange
        var amount = Amount.Create(10m);
        var sameValue = Amount.Create(10m);
        var differentValue = Amount.Create(20m);

        // Act
        var equalsSame = amount.Equals((object)sameValue);
        var equalsDifferent = amount.Equals((object)differentValue);
        var equalsOtherType = amount.Equals("10");
        var equalsNull = amount.Equals((object?)null);

        // Asserts callback
        equalsSame.Should().BeTrue();
        equalsDifferent.Should().BeFalse();
        equalsOtherType.Should().BeFalse();
        equalsNull.Should().BeFalse();
    }

    [Fact]
    public void GetHashCode_is_equal_for_equal_values()
    {
        // Arrange
        var first = Amount.Create(10m);
        var second = Amount.Create(10m);

        // Act
        var firstHash = first.GetHashCode();
        var secondHash = second.GetHashCode();

        // Asserts callback
        firstHash.Should().Be(secondHash);
    }

    [Fact]
    public void ToString_uses_invariant_culture()
    {
        // Arrange
        var amount = Amount.Create(1234.5m);

        // Act
        var text = amount.ToString();

        // Asserts callback
        text.Should().Be("1234.5");
    }
}
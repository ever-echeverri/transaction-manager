using FluentAssertions;
using TransactionService.Domain.Entities.Transaction.ValueObjects;
using TransactionService.Domain.SharedKernel;

namespace TransactionService.Domain.Test.ValueObjects;

public sealed class AccountIdTests
{
    [Fact]
    public void Create_with_valid_value_returns_account_id_with_value()
    {
        // Arrange
        var value = Guid.Parse("11111111-1111-4111-8111-111111111111");

        // Act
        var accountId = AccountId.Create(value, "Source");

        // Asserts callback
        accountId.Value.Should().Be(value);
    }

    [Theory]
    [InlineData("Source")]
    [InlineData("Target")]
    public void Create_with_empty_value_throws_domain_exception_with_role(string role)
    {
        // Arrange
        var value = Guid.Empty;

        // Act
        var exception = Record.Exception(() => AccountId.Create(value, role));

        // Asserts callback
        exception.Should()
            .BeOfType<DomainException>()
            .Which.Message.Should()
            .Be($"{role} account ID cannot be empty.");
    }

    [Fact]
    public void From_creates_account_id_without_validation()
    {
        // Arrange
        var value = Guid.NewGuid();

        // Act
        var accountId = AccountId.From(value);

        // Asserts callback
        accountId.Value.Should().Be(value);
    }

    [Fact]
    public void Equals_returns_true_for_same_value_and_false_for_null_or_different_value()
    {
        // Arrange
        var value = Guid.NewGuid();
        var accountId = AccountId.From(value);
        var sameValue = AccountId.From(value);
        var differentValue = AccountId.From(Guid.NewGuid());

        // Act
        var equalsSame = accountId.Equals(sameValue);
        var equalsDifferent = accountId.Equals(differentValue);
        var equalsNull = accountId.Equals((AccountId?)null);

        // Asserts callback
        equalsSame.Should().BeTrue();
        equalsDifferent.Should().BeFalse();
        equalsNull.Should().BeFalse();
    }

    [Fact]
    public void Equals_object_returns_true_only_for_account_id_with_same_value()
    {
        // Arrange
        var value = Guid.NewGuid();
        var accountId = AccountId.From(value);
        var sameValue = AccountId.From(value);
        var differentValue = AccountId.From(Guid.NewGuid());

        // Act
        var equalsSame = accountId.Equals((object)sameValue);
        var equalsDifferent = accountId.Equals((object)differentValue);
        var equalsOtherType = accountId.Equals(value.ToString());
        var equalsNull = accountId.Equals((object?)null);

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
        var value = Guid.NewGuid();
        var first = AccountId.From(value);
        var second = AccountId.From(value);

        // Act
        var firstHash = first.GetHashCode();
        var secondHash = second.GetHashCode();

        // Asserts callback
        firstHash.Should().Be(secondHash);
    }

    [Fact]
    public void ToString_returns_value_as_string()
    {
        // Arrange
        var value = Guid.NewGuid();
        var accountId = AccountId.From(value);

        // Act
        var text = accountId.ToString();

        // Asserts callback
        text.Should().Be(value.ToString());
    }
}
using FluentAssertions;
using TransactionService.Domain.Entities.Transaction.Exceptions;
using TransactionService.Domain.SharedKernel;

namespace TransactionService.Domain.Test.Entities;

public sealed class TransactionNotFoundExceptionTests
{
    [Fact]
    public void Constructor_includes_transaction_id_in_message()
    {
        // Arrange
        var transactionId = Guid.Parse("44444444-4444-4444-4444-444444444444");

        // Act
        var exception = new TransactionNotFoundException(transactionId);

        // Asserts callback
        exception.Should().BeOfType<TransactionNotFoundException>();
        exception.Message.Should().Be($"Transaction '{transactionId}' was not found.");
        exception.Should().BeAssignableTo<DomainException>();
    }
}
using TransactionService.Domain.SharedKernel;

namespace TransactionService.Domain.Entities.Transaction.Exceptions;

public sealed class TransactionNotFoundException : DomainException
{
    public TransactionNotFoundException(Guid transactionId)
        : base($"Transaction '{transactionId}' was not found.") { }
}

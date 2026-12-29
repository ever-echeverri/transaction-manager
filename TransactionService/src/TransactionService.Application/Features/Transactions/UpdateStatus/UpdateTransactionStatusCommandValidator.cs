using FluentValidation;
using TransactionService.Domain.Entities.Transaction.Enums;

namespace TransactionService.Application.Features.Transactions.UpdateStatus;

public sealed class UpdateTransactionStatusCommandValidator
    : AbstractValidator<UpdateTransactionStatusCommand>
{
    public UpdateTransactionStatusCommandValidator()
    {
        RuleFor(x => x.TransactionId)
            .NotEmpty()
            .WithMessage("Transaction ID cannot be empty.");

        RuleFor(x => x.Status)
            .IsInEnum()
            .Must(status => status is TransactionStatus.Approved or TransactionStatus.Rejected)
            .WithMessage("Transaction status must be Approved or Rejected.");

        RuleFor(x => x.RejectionReason)
            .NotEmpty()
            .When(x => x.Status == TransactionStatus.Rejected)
            .WithMessage("Rejection reason is required when rejecting a transaction.");
    }
}

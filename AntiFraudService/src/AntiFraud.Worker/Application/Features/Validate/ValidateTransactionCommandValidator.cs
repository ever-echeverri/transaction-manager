using FluentValidation;

namespace AntiFraud.Worker.Application.Features.Validate;

public sealed class ValidateTransactionCommandValidator
    : AbstractValidator<ValidateTransactionCommand>
{
    public ValidateTransactionCommandValidator()
    {
        RuleFor(x => x.TransactionId)
            .NotEmpty()
            .WithMessage("Transaction ID cannot be empty.");

        RuleFor(x => x.SourceAccountId)
            .NotEmpty()
            .WithMessage("Source account ID cannot be empty.");

        RuleFor(x => x.Amount)
            .GreaterThan(0m)
            .WithMessage("Transaction amount must be greater than zero.");

        RuleFor(x => x.TransferType)
            .IsInEnum()
            .WithMessage("Transfer type must be Internal, External or Payment.");

        RuleFor(x => x.Status)
            .IsInEnum()
            .WithMessage("Transaction status is not valid.");
    }
}

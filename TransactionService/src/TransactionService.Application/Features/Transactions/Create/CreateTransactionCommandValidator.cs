using FluentValidation;

namespace TransactionService.Application.Features.Transactions.Create;

public sealed class CreateTransactionCommandValidator : AbstractValidator<CreateTransactionCommand>
{
    public CreateTransactionCommandValidator()
    {
        RuleFor(x => x.SourceAccountId)
            .NotEmpty()
            .WithMessage("Source account ID cannot be empty.");

        RuleFor(x => x.TargetAccountId)
            .NotEmpty()
            .WithMessage("Target account ID cannot be empty.");

        RuleFor(x => x.Amount)
            .GreaterThan(0m)
            .WithMessage("Transaction amount must be greater than zero.");

        RuleFor(x => x.TransferType)
            .IsInEnum()
            .WithMessage("Transfer type must be Internal, External or Payment.");
    }
}

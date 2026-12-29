using MediatR;
using AntiFraud.Worker.Domain.Entities.Transaction.Enums;

namespace AntiFraud.Worker.Application.Features.Validate;

public sealed record ValidateTransactionCommand : IRequest<TransactionValidationResult>
{
    public Guid TransactionId { get; init; }

    public Guid SourceAccountId { get; init; }

    public Guid TargetAccountId { get; init; }

    public TransferType TransferType { get; init; }

    public decimal Amount { get; init; }

    public TransactionStatus Status { get; init; }

    public DateTime OccurredAtUtc { get; init; }
}

using MediatR;
using TransactionService.Domain.Repositories;

namespace TransactionService.Application.Features.Transactions.Summary;

public sealed class GetTransactionSummaryQueryHandler
    : IRequestHandler<GetTransactionSummaryQuery, TransactionSummaryDto>
{
    private readonly ITransactionRepository _repository;

    public GetTransactionSummaryQueryHandler(ITransactionRepository repository)
    {
        _repository = repository;
    }

    public async Task<TransactionSummaryDto> Handle(
        GetTransactionSummaryQuery request,
        CancellationToken cancellationToken
    )
    {
        var summary = await _repository.GetSummaryAsync(cancellationToken);
        return new TransactionSummaryDto
        {
            TotalCount = summary.TotalCount,
            PendingCount = summary.PendingCount,
            ApprovedCount = summary.ApprovedCount,
            RejectedCount = summary.RejectedCount,
            TotalAmount = summary.TotalAmount,
            PendingAmount = summary.PendingAmount,
            ApprovedAmount = summary.ApprovedAmount,
            RejectedAmount = summary.RejectedAmount,
        };
    }
}

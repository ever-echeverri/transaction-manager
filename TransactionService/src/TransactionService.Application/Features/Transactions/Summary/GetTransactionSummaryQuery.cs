using MediatR;

namespace TransactionService.Application.Features.Transactions.Summary;

public sealed record GetTransactionSummaryQuery : IRequest<TransactionSummaryDto>;

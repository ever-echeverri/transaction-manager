using Microsoft.EntityFrameworkCore;
using AntiFraud.Worker.Domain.Entities.FraudAssessment;
using AntiFraud.Worker.Domain.Entities.Transaction.Enums;
using AntiFraud.Worker.Domain.Entities.Transaction.ValueObjects;
using AntiFraud.Worker.Domain.Repositories;

namespace AntiFraud.Worker.Persistence.Repositories;

public sealed class FraudAssessmentRepository : IFraudAssessmentRepository
{
    private readonly AntiFraudDbContext _context;

    public FraudAssessmentRepository(AntiFraudDbContext context)
    {
        _context = context;
    }

    public async Task<bool> ExistsAsync(
        Guid transactionId,
        CancellationToken cancellationToken = default
    )
    {
        return await _context
            .FraudAssessments.AsNoTracking()
            .AnyAsync(
                assessment => assessment.TransactionId == transactionId,
                cancellationToken
            )
            .ConfigureAwait(false);
    }

    public async Task<decimal> GetDailyTotalAsync(
        Guid sourceAccountId,
        TransferType transferType,
        DateTime dayStartUtc,
        DateTime dayEndUtc,
        CancellationToken cancellationToken = default
    )
    {
        var accountId = AccountId.From(sourceAccountId);
        var total = await _context
            .FraudAssessments.AsNoTracking()
            .Where(assessment =>
                assessment.SourceAccountId == accountId
                && assessment.TransferType == transferType
                && assessment.OccurredAtUtc >= dayStartUtc
                && assessment.OccurredAtUtc < dayEndUtc
            )
            .SumAsync(assessment => (decimal?)assessment.Amount.Value, cancellationToken)
            .ConfigureAwait(false);

        return total ?? 0m;
    }

    public async Task AddAsync(
        FraudAssessment assessment,
        CancellationToken cancellationToken = default
    )
    {
        await _context
            .FraudAssessments.AddAsync(assessment, cancellationToken)
            .ConfigureAwait(false);
    }
}

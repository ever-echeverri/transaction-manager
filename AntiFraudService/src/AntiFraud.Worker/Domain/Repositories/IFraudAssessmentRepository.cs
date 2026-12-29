using AntiFraud.Worker.Domain.Entities.FraudAssessment;

namespace AntiFraud.Worker.Domain.Repositories;

public interface IFraudAssessmentRepository
{
    Task<bool> ExistsAsync(Guid transactionId, CancellationToken cancellationToken = default);

    Task<decimal> GetDailyTotalAsync(
        Guid sourceAccountId,
        DateTime dayStartUtc,
        DateTime dayEndUtc,
        CancellationToken cancellationToken = default
    );

    Task AddAsync(FraudAssessment assessment, CancellationToken cancellationToken = default);
}

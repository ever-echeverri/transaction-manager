using AntiFraud.Worker.Domain.Entities.Transaction.Enums;

namespace AntiFraud.Worker.Domain.Services.AntiFraud;

public sealed class AntiFraudRuleService
{
    public const decimal InternalMaxIndividualAmount = 2000m;
    public const decimal InternalMaxDailyTotalAmount = 20000m;
    public const decimal ExternalMaxIndividualAmount = 1000m;
    public const decimal ExternalMaxDailyTotalAmount = 10000m;

    public FraudEvaluationResult Evaluate(
        decimal amount,
        decimal accumulatedDailyTotal,
        TransferType transferType
    )
    {
        var (maxIndividualAmount, maxDailyTotalAmount) = transferType switch
        {
            TransferType.Internal => (InternalMaxIndividualAmount, InternalMaxDailyTotalAmount),
            TransferType.External => (ExternalMaxIndividualAmount, ExternalMaxDailyTotalAmount),
            _ => throw new SharedKernel.DomainException("Transfer type is not valid."),
        };

        var reasons = new List<string>();

        if (amount > maxIndividualAmount)
            reasons.Add($"Transaction amount cannot exceed: {maxIndividualAmount}");

        if (accumulatedDailyTotal + amount > maxDailyTotalAmount)
            reasons.Add($"Total transactions for the day cannot exceed {maxDailyTotalAmount}");

        return reasons.Count == 0
            ? FraudEvaluationResult.Approved()
            : FraudEvaluationResult.Rejected(string.Join(", ", reasons));
    }
}

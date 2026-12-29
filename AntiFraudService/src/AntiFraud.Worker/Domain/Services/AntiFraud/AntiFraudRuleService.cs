namespace AntiFraud.Worker.Domain.Services.AntiFraud;

public sealed class AntiFraudRuleService
{
    public const decimal MaxIndividualAmount = 2000m;
    public const decimal MaxDailyTotalAmount = 20000m;
    public const string IndividualAmountRejectionReason = "Transaction amount cannot exceed: 2000";
    public const string DailyTotalRejectionReason =
        "Total transactions for the day cannot exceed 20000";

    public FraudEvaluationResult Evaluate(decimal amount, decimal accumulatedDailyTotal)
    {
        var reasons = new List<string>();

        if (amount > MaxIndividualAmount)
            reasons.Add(IndividualAmountRejectionReason);

        if (accumulatedDailyTotal + amount > MaxDailyTotalAmount)
            reasons.Add(DailyTotalRejectionReason);

        return reasons.Count == 0
            ? FraudEvaluationResult.Approved()
            : FraudEvaluationResult.Rejected(string.Join(", ", reasons));
    }
}

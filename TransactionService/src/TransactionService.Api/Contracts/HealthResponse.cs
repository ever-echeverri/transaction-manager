namespace TransactionService.Api.Contracts;

public sealed record HealthResponse
{
    public string Status { get; init; } = string.Empty;

    public DateTime TimestampUtc { get; init; }
}

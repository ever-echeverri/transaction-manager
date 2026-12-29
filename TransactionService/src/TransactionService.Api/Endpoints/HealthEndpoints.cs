using TransactionService.Api.Contracts;
using TransactionService.Infrastructure.Persistence;
using TransactionService.Infrastructure.Serialization;

namespace TransactionService.Api.Endpoints;

public static class HealthEndpoints
{
    public static void MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/health", GetHealthAsync)
            .WithTags("Health")
            .WithName("GetHealth")
            .WithSummary("Estado del servicio y de la base de datos")
            .Produces<HealthResponse>(StatusCodes.Status200OK)
            .Produces<HealthResponse>(StatusCodes.Status503ServiceUnavailable);
    }

    private static async Task<IResult> GetHealthAsync(
        TransactionDbContext dbContext,
        TimeProvider timeProvider,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken
    )
    {
        var logger = loggerFactory.CreateLogger("Health");
        bool isHealthy;

        try
        {
            isHealthy = await dbContext.Database.CanConnectAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Database health check failed.");
            isHealthy = false;
        }

        var response = new HealthResponse
        {
            Status = isHealthy ? "Healthy" : "Unhealthy",
            TimestampUtc = timeProvider.GetUtcNow().UtcDateTime,
        };

        return Results.Json(
            response,
            ApiJsonSerializerOptions.Default,
            statusCode: isHealthy
                ? StatusCodes.Status200OK
                : StatusCodes.Status503ServiceUnavailable
        );
    }
}

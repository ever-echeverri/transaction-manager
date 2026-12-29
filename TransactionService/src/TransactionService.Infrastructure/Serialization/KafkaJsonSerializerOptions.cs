using System.Text.Json;

namespace TransactionService.Infrastructure.Serialization;

/// <summary>
/// Kafka event JSON: camelCase property names and numeric enums (no string enum converter).
/// </summary>
public static class KafkaJsonSerializerOptions
{
    private static readonly Lazy<JsonSerializerOptions> Shared = new(Create);

    public static JsonSerializerOptions Default => Shared.Value;

    public static JsonSerializerOptions Create()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
        };
        return options;
    }
}

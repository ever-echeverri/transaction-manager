using System.Text.Json;
using System.Text.Json.Serialization;

namespace TransactionService.Infrastructure.Serialization;

public static class ApiJsonSerializerOptions
{
    private static readonly Lazy<JsonSerializerOptions> Shared = new(Create);

    public static JsonSerializerOptions Default => Shared.Value;

    public static JsonSerializerOptions Create()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        Configure(options);
        return options;
    }

    public static void Configure(JsonSerializerOptions options)
    {
        options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.PropertyNameCaseInsensitive = true;

        if (!options.Converters.Any(converter => converter is JsonStringEnumConverter))
            options.Converters.Add(new JsonStringEnumConverter());
    }
}

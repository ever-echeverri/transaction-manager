using System.Text.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using TransactionService.Domain.Entities.Transaction.Enums;
using TransactionService.Infrastructure.Serialization;

namespace TransactionService.Infrastructure.Test.Serialization;

public sealed class ApiJsonSerializerOptionsTests
{
    [Fact]
    public void Default_serializes_enums_as_strings_with_camel_case_properties()
    {
        // Arrange
        var value = new SamplePayload { TransferType = TransferType.External };

        // Act
        var json = JsonSerializer.Serialize(value, ApiJsonSerializerOptions.Default);

        // Asserts callback
        using var document = JsonDocument.Parse(json);
        document.RootElement.GetProperty("transferType").GetString().Should().Be("External");
    }

    [Fact]
    public void Create_returns_options_with_camel_case_case_insensitive_and_string_enums()
    {
        // Arrange
        var value = new SamplePayload
        {
            TransferType = TransferType.External,
            Amount = 1500.75m,
            OccurredAtUtc = new DateTime(2026, 4, 20, 15, 0, 0, DateTimeKind.Utc),
        };

        // Act
        var options = ApiJsonSerializerOptions.Create();
        var json = JsonSerializer.Serialize(value, options);
        var roundTrip = JsonSerializer.Deserialize<SamplePayload>(json, options);

        // Asserts callback
        options.PropertyNamingPolicy.Should().Be(JsonNamingPolicy.CamelCase);
        options.PropertyNameCaseInsensitive.Should().BeTrue();
        options.Converters.Should().ContainSingle(converter => converter is JsonStringEnumConverter);
        using var document = JsonDocument.Parse(json);
        document.RootElement.GetProperty("transferType").GetString().Should().Be("External");
        roundTrip.Should().NotBeNull();
        roundTrip!.Amount.Should().Be(1500.75m);
        roundTrip.OccurredAtUtc.Should().Be(value.OccurredAtUtc);
        roundTrip.TransferType.Should().Be(TransferType.External);
    }

    [Fact]
    public void Configure_does_not_add_duplicate_string_enum_converter()
    {
        // Arrange
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());

        // Act
        ApiJsonSerializerOptions.Configure(options);

        // Asserts callback
        options.Converters.Should().ContainSingle(converter => converter is JsonStringEnumConverter);
    }

    private sealed record SamplePayload
    {
        public TransferType TransferType { get; init; }

        public decimal Amount { get; init; }

        public DateTime OccurredAtUtc { get; init; }
    }
}
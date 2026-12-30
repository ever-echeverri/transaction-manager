using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using NSubstitute;
using TransactionService.Domain.Entities.Transaction.Events;

namespace TransactionService.Api.Test.Endpoints;

public sealed class TransactionEndpointsEdgeTests
{
    private static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response)
    {
        var content = await response.Content.ReadAsStringAsync();
        return JsonDocument.Parse(content).RootElement.Clone();
    }

    private static object ValidRequest() =>
        new
        {
            sourceAccountId = "11111111-1111-4111-8111-111111111111",
            targetAccountId = "22222222-2222-4222-8222-222222222222",
            transferType = "Internal",
            amount = 1500m,
        };

    [Fact]
    public async Task Health_returns_503_unhealthy_when_database_check_fails()
    {
        // Arrange
        using var factory = new TransactionApiFactory(databaseUnavailable: true);
        using var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/health");

        // Asserts callback
        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        var json = await ReadJsonAsync(response);
        json.GetProperty("status").GetString().Should().Be("Unhealthy");
        json.TryGetProperty("timestampUtc", out _).Should().BeTrue();
    }

    [Fact]
    public async Task List_accepts_valid_status_filter_and_query_options()
    {
        // Arrange
        using var factory = new TransactionApiFactory();
        using var client = factory.CreateClient();
        var created = await client.PostAsJsonAsync("/api/transactions", ValidRequest());
        created.StatusCode.Should().Be(HttpStatusCode.Created);

        // Act
        var response = await client.GetAsync(
            "/api/transactions?page=1&pageSize=5&status=pending&searchTerm=internal&sortBy=amount&sortOrder=asc"
        );

        // Asserts Mocks
        await factory
            .PublisherMock
            .Received(1)
            .PublishTransactionCreatedAsync(
                Arg.Any<TransactionCreatedEvent>(),
                Arg.Any<CancellationToken>()
            );

        // Asserts callback
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await ReadJsonAsync(response);
        json.GetProperty("page").GetInt32().Should().Be(1);
        json.GetProperty("pageSize").GetInt32().Should().Be(5);
        json.GetProperty("totalCount").GetInt32().Should().Be(1);
        json.GetProperty("items").GetArrayLength().Should().Be(1);
    }

    [Fact]
    public async Task List_returns_400_problem_for_numeric_undefined_status()
    {
        // Arrange
        using var factory = new TransactionApiFactory();
        using var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/transactions?status=99");

        // Asserts callback
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var json = await ReadJsonAsync(response);
        json.GetProperty("title").GetString().Should().Be("Invalid status filter");
    }

    [Fact]
    public async Task Get_by_id_returns_transaction_details_when_it_exists()
    {
        // Arrange
        using var factory = new TransactionApiFactory();
        using var client = factory.CreateClient();
        var createResponse = await client.PostAsJsonAsync("/api/transactions", ValidRequest());
        var created = await ReadJsonAsync(createResponse);
        var id = created.GetProperty("id").GetGuid();

        // Act
        var response = await client.GetAsync($"/api/transactions/{id}");

        // Asserts callback
        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var detail = await ReadJsonAsync(response);
        detail.GetProperty("id").GetGuid().Should().Be(id);
        detail.GetProperty("status").GetString().Should().Be("Pending");
        detail.GetProperty("transferType").GetString().Should().Be("Internal");
        detail.GetProperty("amount").GetDecimal().Should().Be(1500m);
    }
}
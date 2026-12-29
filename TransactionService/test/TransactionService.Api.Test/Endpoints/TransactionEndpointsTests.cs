using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using NSubstitute;
using TransactionService.Domain.Entities.Transaction.Events;

namespace TransactionService.Api.Test.Endpoints;

public sealed class TransactionEndpointsTests
{
    private static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response)
    {
        var content = await response.Content.ReadAsStringAsync();
        return JsonDocument.Parse(content).RootElement.Clone();
    }

    private static object ValidRequest(
        string source = "11111111-1111-4111-8111-111111111111",
        string target = "22222222-2222-4222-8222-222222222222",
        string transferType = "Internal",
        decimal amount = 1500m
    ) => new { sourceAccountId = source, targetAccountId = target, transferType, amount };

    [Fact]
    public async Task List_returns_empty_page_when_there_are_no_transactions()
    {
        // Arrange
        using var factory = new TransactionApiFactory();
        using var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/transactions");

        // Asserts callback
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await ReadJsonAsync(response);
        json.GetProperty("items").GetArrayLength().Should().Be(0);
        json.GetProperty("page").GetInt32().Should().Be(1);
        json.GetProperty("pageSize").GetInt32().Should().Be(10);
        json.GetProperty("totalCount").GetInt32().Should().Be(0);
    }

    [Fact]
    public async Task Create_returns_201_pending_transaction_and_publishes_event()
    {
        // Arrange
        using var factory = new TransactionApiFactory();
        using var client = factory.CreateClient();
        TransactionCreatedEvent? publishedEvent = null;
        factory
            .PublisherMock
            .When(publisher =>
                publisher.PublishTransactionCreatedAsync(
                    Arg.Any<TransactionCreatedEvent>(),
                    Arg.Any<CancellationToken>()
                )
            )
            .Do(call => publishedEvent = call.ArgAt<TransactionCreatedEvent>(0));

        // Act
        var response = await client.PostAsJsonAsync("/api/transactions", ValidRequest());
        var json = await ReadJsonAsync(response);
        var id = json.GetProperty("id").GetGuid();
        var getResponse = await client.GetAsync($"/api/transactions/{id}");
        var detail = await ReadJsonAsync(getResponse);

        // Asserts Mocks
        await factory
            .PublisherMock
            .Received(1)
            .PublishTransactionCreatedAsync(
                Arg.Any<TransactionCreatedEvent>(),
                Arg.Any<CancellationToken>()
            );

        // Asserts callback
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        json.GetProperty("status").GetString().Should().Be("Pending");
        json.GetProperty("transferType").GetString().Should().Be("Internal");
        response.Headers.Location!.ToString().Should().Be($"/api/transactions/{id}");

        publishedEvent.Should().NotBeNull();
        publishedEvent!.TransactionId.Should().Be(id);

        getResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        detail.GetProperty("id").GetGuid().Should().Be(id);
    }

    [Fact]
    public async Task Create_returns_400_problem_for_invalid_payload()
    {
        // Arrange
        using var factory = new TransactionApiFactory();
        using var client = factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync(
            "/api/transactions",
            ValidRequest(source: "00000000-0000-0000-0000-000000000000", amount: 0m)
        );
        var json = await ReadJsonAsync(response);

        // Asserts Mocks
        await factory
            .PublisherMock
            .DidNotReceive()
            .PublishTransactionCreatedAsync(
                Arg.Any<TransactionCreatedEvent>(),
                Arg.Any<CancellationToken>()
            );

        // Asserts callback
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        json.GetProperty("errors").TryGetProperty("sourceAccountId", out _).Should().BeTrue();
        json.GetProperty("errors").TryGetProperty("amount", out _).Should().BeTrue();
    }

    [Fact]
    public async Task Get_by_id_returns_404_problem_when_transaction_does_not_exist()
    {
        // Arrange
        using var factory = new TransactionApiFactory();
        using var client = factory.CreateClient();
        var missingId = Guid.NewGuid();

        // Act
        var response = await client.GetAsync($"/api/transactions/{missingId}");

        // Asserts callback
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
    }

    [Fact]
    public async Task List_returns_400_problem_for_invalid_status_filter()
    {
        // Arrange
        using var factory = new TransactionApiFactory();
        using var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/transactions?status=Unknown");

        // Asserts callback
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Summary_returns_counts_and_amounts_by_status()
    {
        // Arrange
        using var factory = new TransactionApiFactory();
        using var client = factory.CreateClient();

        // Act
        var createResponse = await client.PostAsJsonAsync("/api/transactions", ValidRequest());
        var response = await client.GetAsync("/api/transactions/summary");

        // Asserts Mocks
        await factory
            .PublisherMock
            .Received(1)
            .PublishTransactionCreatedAsync(
                Arg.Any<TransactionCreatedEvent>(),
                Arg.Any<CancellationToken>()
            );

        // Asserts callback
        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await ReadJsonAsync(response);
        json.GetProperty("totalCount").GetInt32().Should().Be(1);
        json.GetProperty("pendingCount").GetInt32().Should().Be(1);
        json.GetProperty("approvedCount").GetInt32().Should().Be(0);
        json.GetProperty("rejectedCount").GetInt32().Should().Be(0);
        json.GetProperty("totalAmount").GetDecimal().Should().Be(1500m);
        json.GetProperty("pendingAmount").GetDecimal().Should().Be(1500m);
        json.GetProperty("approvedAmount").GetDecimal().Should().Be(0m);
        json.GetProperty("rejectedAmount").GetDecimal().Should().Be(0m);
    }

    [Fact]
    public async Task Health_returns_healthy_when_database_is_available()
    {
        // Arrange
        using var factory = new TransactionApiFactory();
        using var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/health");

        // Asserts callback
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await ReadJsonAsync(response);
        json.GetProperty("status").GetString().Should().Be("Healthy");
        json.TryGetProperty("timestampUtc", out _).Should().BeTrue();
    }
}

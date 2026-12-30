using System.Text.Json;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Logging;
using NSubstitute;
using TransactionService.Api.Middleware;
using TransactionService.Domain.SharedKernel;

namespace TransactionService.Api.Test.Middleware;

public sealed class ExceptionHandlingMiddlewareEdgeTests
{
    private sealed class TestHttpResponseFeature : IHttpResponseFeature
    {
        public int StatusCode { get; set; } = StatusCodes.Status200OK;

        public string? ReasonPhrase { get; set; }

        public IHeaderDictionary Headers { get; set; } = new HeaderDictionary();

        public Stream Body { get; set; } = new MemoryStream();

        public bool HasStarted { get; set; }

        public void OnStarting(Func<object, Task> callback, object state) { }

        public void OnCompleted(Func<object, Task> callback, object state) { }
    }

    private static ExceptionHandlingMiddleware CreateMiddleware(
        Exception exception,
        ILogger<ExceptionHandlingMiddleware> loggerMock
    ) => new(_ => Task.FromException(exception), loggerMock);

    private static DefaultHttpContext CreateContext()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/transactions";
        context.Response.Body = new MemoryStream();
        return context;
    }

    private static async Task<string> ReadBodyAsync(DefaultHttpContext context)
    {
        context.Response.Body.Position = 0;
        using var reader = new StreamReader(context.Response.Body);
        return await reader.ReadToEndAsync();
    }

    [Fact]
    public async Task Bad_http_request_exception_returns_400_problem()
    {
        // Arrange
        var context = CreateContext();
        var loggerMock = Substitute.For<ILogger<ExceptionHandlingMiddleware>>();
        var middleware = CreateMiddleware(
            new BadHttpRequestException("Malformed body"),
            loggerMock
        );

        // Act
        await middleware.InvokeAsync(context);

        // Asserts Mocks
        loggerMock.ReceivedCalls().Should().BeEmpty();

        // Asserts callback
        context.Response.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        context.Response.ContentType.Should().Be("application/problem+json");
        var body = await ReadBodyAsync(context);
        using var json = JsonDocument.Parse(body);
        json.RootElement.GetProperty("title").GetString().Should().Be("Invalid request");
        json.RootElement
            .GetProperty("detail")
            .GetString()
            .Should()
            .Be("The request body or parameters are not valid.");
    }

    [Fact]
    public async Task Operation_canceled_exception_with_aborted_request_writes_nothing()
    {
        // Arrange
        var context = CreateContext();
        using var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();
        context.RequestAborted = cancellationTokenSource.Token;
        var loggerMock = Substitute.For<ILogger<ExceptionHandlingMiddleware>>();
        var middleware = CreateMiddleware(
            new OperationCanceledException(cancellationTokenSource.Token),
            loggerMock
        );

        // Act
        await middleware.InvokeAsync(context);

        // Asserts Mocks
        loggerMock.ReceivedCalls().Should().BeEmpty();

        // Asserts callback
        context.Response.StatusCode.Should().Be(StatusCodes.Status200OK);
        (await ReadBodyAsync(context)).Should().BeEmpty();
        context.Response.ContentType.Should().BeNull();
    }

    [Fact]
    public async Task Operation_canceled_exception_without_aborted_request_returns_500_problem()
    {
        // Arrange
        var context = CreateContext();
        var loggerMock = Substitute.For<ILogger<ExceptionHandlingMiddleware>>();
        var middleware = CreateMiddleware(
            new OperationCanceledException("Timed out"),
            loggerMock
        );

        // Act
        await middleware.InvokeAsync(context);

        // Asserts Mocks
        loggerMock
            .ReceivedCalls()
            .Should()
            .ContainSingle(call => call.GetMethodInfo().Name == "Log");

        // Asserts callback
        context.Response.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
        var body = await ReadBodyAsync(context);
        using var json = JsonDocument.Parse(body);
        json.RootElement.GetProperty("title").GetString().Should().Be("Internal error");
    }

    [Fact]
    public async Task Response_already_started_is_not_overwritten()
    {
        // Arrange
        var context = CreateContext();
        var feature = new TestHttpResponseFeature { HasStarted = true };
        context.Features.Set<IHttpResponseFeature>(feature);
        var loggerMock = Substitute.For<ILogger<ExceptionHandlingMiddleware>>();
        var middleware = CreateMiddleware(
            new DomainException("Transfer type is not valid."),
            loggerMock
        );

        // Act
        await middleware.InvokeAsync(context);

        // Asserts Mocks
        loggerMock.ReceivedCalls().Should().BeEmpty();

        // Asserts callback
        context.Response.StatusCode.Should().Be(StatusCodes.Status200OK);
        feature.Body.Length.Should().Be(0);
        context.Response.ContentType.Should().BeNull();
    }

    [Fact]
    public async Task Validation_exception_with_empty_property_name_uses_empty_error_key()
    {
        // Arrange
        var context = CreateContext();
        var loggerMock = Substitute.For<ILogger<ExceptionHandlingMiddleware>>();
        var exception = new ValidationException([
            new ValidationFailure(string.Empty, "Request is invalid."),
        ]);
        var middleware = CreateMiddleware(exception, loggerMock);

        // Act
        await middleware.InvokeAsync(context);

        // Asserts Mocks
        loggerMock.ReceivedCalls().Should().BeEmpty();

        // Asserts callback
        context.Response.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        var body = await ReadBodyAsync(context);
        using var json = JsonDocument.Parse(body);
        var errors = json.RootElement.GetProperty("errors");
        errors.TryGetProperty(string.Empty, out var emptyKeyErrors).Should().BeTrue();
        emptyKeyErrors[0].GetString().Should().Be("Request is invalid.");
    }

    [Fact]
    public async Task Validation_exception_without_errors_returns_400_without_errors_property()
    {
        // Arrange
        var context = CreateContext();
        var loggerMock = Substitute.For<ILogger<ExceptionHandlingMiddleware>>();
        var exception = new ValidationException(Array.Empty<ValidationFailure>());
        var middleware = CreateMiddleware(exception, loggerMock);

        // Act
        await middleware.InvokeAsync(context);

        // Asserts Mocks
        loggerMock.ReceivedCalls().Should().BeEmpty();

        // Asserts callback
        context.Response.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        var body = await ReadBodyAsync(context);
        using var json = JsonDocument.Parse(body);
        json.RootElement.TryGetProperty("errors", out _).Should().BeFalse();
    }
}
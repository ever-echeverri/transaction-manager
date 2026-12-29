using System.Text.Json;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using NSubstitute;
using TransactionService.Api.Middleware;
using TransactionService.Domain.Entities.Transaction.Exceptions;
using TransactionService.Domain.SharedKernel;

namespace TransactionService.Api.Test.Middleware;

public sealed class ExceptionHandlingMiddlewareTests
{
    private static ExceptionHandlingMiddleware CreateMiddleware(
        Exception exception,
        ILogger<ExceptionHandlingMiddleware> loggerMock
    )
    {
        return new ExceptionHandlingMiddleware(
            _ => Task.FromException(exception),
            loggerMock
        );
    }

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
    public async Task Validation_exception_returns_400_problem_with_camel_case_errors()
    {
        // Arrange
        var context = CreateContext();
        var loggerMock = Substitute.For<ILogger<ExceptionHandlingMiddleware>>();
        var exception = new ValidationException([
            new ValidationFailure("SourceAccountId", "Source account ID cannot be empty."),
            new ValidationFailure("Amount", "Transaction amount must be greater than zero."),
        ]);
        var middleware = CreateMiddleware(exception, loggerMock);

        // Act
        await middleware.InvokeAsync(context);

        // Asserts Mocks
        loggerMock.ReceivedCalls().Should().BeEmpty();

        // Asserts callback
        context.Response.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        context.Response.ContentType.Should().Be("application/problem+json");
        var body = await ReadBodyAsync(context);
        using var json = JsonDocument.Parse(body);
        json.RootElement.GetProperty("status").GetInt32().Should().Be(400);
        var errors = json.RootElement.GetProperty("errors");
        errors.GetProperty("sourceAccountId")[0].GetString().Should().Be("Source account ID cannot be empty.");
        errors.GetProperty("amount")[0].GetString().Should().Be("Transaction amount must be greater than zero.");
    }

    [Fact]
    public async Task Transaction_not_found_returns_404_problem()
    {
        // Arrange
        var context = CreateContext();
        var loggerMock = Substitute.For<ILogger<ExceptionHandlingMiddleware>>();
        var id = Guid.NewGuid();
        var middleware = CreateMiddleware(new TransactionNotFoundException(id), loggerMock);

        // Act
        await middleware.InvokeAsync(context);

        // Asserts Mocks
        loggerMock.ReceivedCalls().Should().BeEmpty();

        // Asserts callback
        context.Response.StatusCode.Should().Be(StatusCodes.Status404NotFound);
        var body = await ReadBodyAsync(context);
        using var json = JsonDocument.Parse(body);
        json.RootElement.GetProperty("detail").GetString().Should().Contain(id.ToString());
    }

    [Fact]
    public async Task Domain_exception_returns_400_problem()
    {
        // Arrange
        var context = CreateContext();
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
        context.Response.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        var body = await ReadBodyAsync(context);
        using var json = JsonDocument.Parse(body);
        json.RootElement.GetProperty("detail").GetString().Should().Be("Transfer type is not valid.");
    }

    [Fact]
    public async Task Unexpected_exception_returns_500_without_leaking_internal_detail()
    {
        // Arrange
        var context = CreateContext();
        var loggerMock = Substitute.For<ILogger<ExceptionHandlingMiddleware>>();
        var middleware = CreateMiddleware(
            new InvalidOperationException("secret failure"),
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
        body.Should().NotContain("secret failure");
        using var json = JsonDocument.Parse(body);
        json.RootElement.GetProperty("detail").GetString().Should().Be("Ha ocurrido un error interno.");
    }
}

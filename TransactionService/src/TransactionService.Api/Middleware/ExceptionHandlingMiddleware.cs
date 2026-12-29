using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using TransactionService.Domain.Entities.Transaction.Exceptions;
using TransactionService.Domain.SharedKernel;
using TransactionService.Infrastructure.Serialization;

namespace TransactionService.Api.Middleware;

public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger
    )
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (ValidationException exception)
        {
            var errors = exception
                .Errors.GroupBy(error => ToCamelCase(error.PropertyName))
                .ToDictionary(
                    group => group.Key,
                    group => group.Select(error => error.ErrorMessage).Distinct().ToArray()
                );
            var detail = string.Join(
                " ",
                exception.Errors.Select(error => error.ErrorMessage).Distinct()
            );

            await WriteProblemAsync(
                context,
                StatusCodes.Status400BadRequest,
                "Datos de entrada inválidos",
                detail,
                errors
            );
        }
        catch (TransactionNotFoundException exception)
        {
            await WriteProblemAsync(
                context,
                StatusCodes.Status404NotFound,
                "Transacción no encontrada",
                exception.Message
            );
        }
        catch (DomainException exception)
        {
            await WriteProblemAsync(
                context,
                StatusCodes.Status400BadRequest,
                "Transacción inválida",
                exception.Message
            );
        }
        catch (BadHttpRequestException)
        {
            await WriteProblemAsync(
                context,
                StatusCodes.Status400BadRequest,
                "Solicitud inválida",
                "El cuerpo o los parámetros de la solicitud no son válidos."
            );
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // Client disconnected; nothing to write.
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Unhandled exception while processing request.");
            await WriteProblemAsync(
                context,
                StatusCodes.Status500InternalServerError,
                "Error interno",
                "Ha ocurrido un error interno."
            );
        }
    }

    private static async Task WriteProblemAsync(
        HttpContext context,
        int statusCode,
        string title,
        string detail,
        IDictionary<string, string[]>? errors = null
    )
    {
        if (context.Response.HasStarted)
            return;

        context.Response.Clear();
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/problem+json";

        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path,
        };

        if (errors is { Count: > 0 })
            problem.Extensions["errors"] = errors;

        await context.Response.WriteAsJsonAsync(
            problem,
            ApiJsonSerializerOptions.Default,
            "application/problem+json",
            context.RequestAborted
        );
    }

    private static string ToCamelCase(string value)
    {
        if (string.IsNullOrEmpty(value))
            return value;

        return char.ToLowerInvariant(value[0]) + value[1..];
    }
}

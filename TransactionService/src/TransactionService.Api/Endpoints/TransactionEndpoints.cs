using MediatR;
using TransactionService.Application.Features.Transactions;
using TransactionService.Application.Features.Transactions.Create;
using TransactionService.Application.Features.Transactions.GetById;
using TransactionService.Application.Features.Transactions.List;
using TransactionService.Application.Features.Transactions.Summary;
using TransactionService.Domain.Entities.Transaction.Enums;

namespace TransactionService.Api.Endpoints;

public static class TransactionEndpoints
{
    public static void MapTransactionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/transactions").WithTags("Transactions");

        group
            .MapPost("", CreateTransactionAsync)
            .WithName("CreateTransaction")
            .WithSummary("Registra una transacción financiera")
            .Produces<TransactionDto>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest);

        group
            .MapGet("/summary", GetSummaryAsync)
            .WithName("GetTransactionSummary")
            .WithSummary("Resumen de transacciones por estado y monto total")
            .Produces<TransactionSummaryDto>();

        group
            .MapGet("/{id:guid}", GetTransactionByIdAsync)
            .WithName("GetTransactionById")
            .WithSummary("Obtiene una transacción por identificador")
            .Produces<TransactionDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group
            .MapGet("", ListTransactionsAsync)
            .WithName("ListTransactions")
            .WithSummary("Lista transacciones con búsqueda, filtro, orden y paginación")
            .Produces<ListTransactionsResult>()
            .ProducesProblem(StatusCodes.Status400BadRequest);
    }

    private static async Task<IResult> CreateTransactionAsync(
        CreateTransactionCommand command,
        ISender sender,
        CancellationToken cancellationToken
    )
    {
        var created = await sender.Send(command, cancellationToken);
        return Results.Created($"/api/transactions/{created.Id}", created);
    }

    private static async Task<IResult> GetTransactionByIdAsync(
        Guid id,
        ISender sender,
        CancellationToken cancellationToken
    )
    {
        var transaction = await sender.Send(new GetTransactionByIdQuery { Id = id }, cancellationToken);
        if (transaction is null)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Transacción no encontrada",
                detail: $"No existe una transacción con identificador '{id}'."
            );
        }

        return Results.Ok(transaction);
    }

    private static async Task<IResult> ListTransactionsAsync(
        ISender sender,
        CancellationToken cancellationToken,
        int? page = null,
        int? pageSize = null,
        string? searchTerm = null,
        string? status = null,
        string? sortBy = null,
        string? sortOrder = null
    )
    {
        TransactionStatus? statusFilter = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (
                !Enum.TryParse<TransactionStatus>(status.Trim(), ignoreCase: true, out var parsed)
                || !Enum.IsDefined(parsed)
            )
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Filtro de estado inválido",
                    detail: $"El estado '{status}' no es válido. Valores permitidos: Pending, Approved, Rejected."
                );
            }

            statusFilter = parsed;
        }

        var result = await sender.Send(
            new ListTransactionsQuery
            {
                Page = page ?? 1,
                PageSize = pageSize ?? 10,
                SearchTerm = searchTerm,
                Status = statusFilter,
                SortBy = sortBy,
                SortOrder = sortOrder,
            },
            cancellationToken
        );

        return Results.Ok(result);
    }

    private static async Task<IResult> GetSummaryAsync(
        ISender sender,
        CancellationToken cancellationToken
    )
    {
        var summary = await sender.Send(new GetTransactionSummaryQuery(), cancellationToken);
        return Results.Ok(summary);
    }
}

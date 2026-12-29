using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using TransactionService.Api.Endpoints;
using TransactionService.Api.Middleware;
using TransactionService.Infrastructure.DependencyInjection;
using TransactionService.Infrastructure.Persistence;
using TransactionService.Infrastructure.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc(
        "v1",
        new OpenApiInfo
        {
            Title = "TransactionService API",
            Version = "v1",
            Description = "API para registrar, consultar y listar transacciones financieras.",
        }
    );
});

var allowedOrigins =
    builder
        .Configuration.GetSection("Cors:AllowedOrigins")
        .Get<string[]>()
        ?.Where(origin => !string.IsNullOrWhiteSpace(origin))
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .ToArray()
    ?? [];

if (allowedOrigins.Length == 0)
{
    throw new InvalidOperationException(
        "Cors:AllowedOrigins must list at least one allowed origin."
    );
}

builder.Services.AddCors(options =>
{
    options.AddPolicy(
        "AllowAngularApp",
        policy =>
        {
            policy
                .WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials()
                .SetPreflightMaxAge(TimeSpan.FromHours(1));
        }
    );
});

builder.Services.ConfigureHttpJsonOptions(options =>
    ApiJsonSerializerOptions.Configure(options.SerializerOptions)
);

builder.Services.AddTransactionServiceInfrastructure(builder.Configuration);
builder.Services.AddTransactionsValidatedConsumer();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    using var migrationScope = app.Services.CreateScope();
    migrationScope
        .ServiceProvider.GetRequiredService<TransactionDbContext>()
        .Database.Migrate();

    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "TransactionService API v1");
        options.RoutePrefix = "swagger";
    });
}

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseCors("AllowAngularApp");

app.MapHealthEndpoints();
app.MapTransactionEndpoints();

app.Run();

public partial class Program;

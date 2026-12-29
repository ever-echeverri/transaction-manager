using AntiFraud.Worker.Application.Common;
using AntiFraud.Worker.Application.Features.Validate;
using AntiFraud.Worker.Domain.Repositories;
using AntiFraud.Worker.Domain.Services.AntiFraud;
using AntiFraud.Worker.Domain.Services.Messaging;
using AntiFraud.Worker.MessageBus.Kafka;
using AntiFraud.Worker.MessageBus.Kafka.Publisher;
using AntiFraud.Worker.MessageBus.Kafka.Subscriber;
using AntiFraud.Worker.Persistence;
using AntiFraud.Worker.Persistence.Repositories;
using Confluent.Kafka;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

var builder = Host.CreateApplicationBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException(
        "ConnectionStrings:DefaultConnection is not configured."
    );

builder.Services.AddDbContext<AntiFraudDbContext>(
    options => options.UseNpgsql(connectionString),
    contextLifetime: ServiceLifetime.Scoped,
    optionsLifetime: ServiceLifetime.Singleton
);

builder.Services.Configure<KafkaOptions>(builder.Configuration.GetSection(KafkaOptions.SectionName));

builder.Services.TryAddSingleton(TimeProvider.System);
builder.Services.AddScoped<IFraudAssessmentRepository, FraudAssessmentRepository>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddSingleton<AntiFraudRuleService>();

builder.Services.AddSingleton<IProducer<string, string>>(provider =>
{
    var kafkaOptions = provider.GetRequiredService<IOptions<KafkaOptions>>().Value;
    if (string.IsNullOrWhiteSpace(kafkaOptions.BootstrapServers))
        throw new InvalidOperationException("Kafka:BootstrapServers is required.");

    var config = new ProducerConfig
    {
        BootstrapServers = kafkaOptions.BootstrapServers,
        Acks = Acks.All,
    };

    return new ProducerBuilder<string, string>(config).Build();
});
builder.Services.AddSingleton<IEventPublisher, KafkaEventPublisher>();

builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(typeof(ValidateTransactionCommand).Assembly)
);
builder.Services.AddValidatorsFromAssembly(typeof(ValidateTransactionCommandValidator).Assembly);
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

builder.Services.AddHostedService<TransactionsCreatedConsumer>();

var host = builder.Build();

if (host.Services.GetRequiredService<IHostEnvironment>().IsDevelopment())
{
    using var migrationScope = host.Services.CreateScope();
    migrationScope
        .ServiceProvider.GetRequiredService<AntiFraudDbContext>()
        .Database.Migrate();
}

await host.RunAsync();

using Confluent.Kafka;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using TransactionService.Application.Features.Common;
using TransactionService.Application.Features.Transactions.Create;
using TransactionService.Domain.Repositories;
using TransactionService.Domain.Services.Messaging;
using TransactionService.Infrastructure.Messaging.Kafka;
using TransactionService.Infrastructure.Messaging.Kafka.Publisher;
using TransactionService.Infrastructure.Messaging.Kafka.Subscriber;
using TransactionService.Infrastructure.Persistence;
using TransactionService.Infrastructure.Persistence.Repositories;

namespace TransactionService.Infrastructure.DependencyInjection;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddTransactionServiceInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                "ConnectionStrings:DefaultConnection is not configured."
            );

        services.AddDbContext<TransactionDbContext>(
            options => options.UseNpgsql(connectionString),
            contextLifetime: ServiceLifetime.Scoped,
            optionsLifetime: ServiceLifetime.Singleton
        );

        services.Configure<KafkaOptions>(configuration.GetSection(KafkaOptions.SectionName));

        services.TryAddSingleton(TimeProvider.System);

        services.AddScoped<ITransactionRepository, TransactionRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddSingleton<IProducer<string, string>>(provider =>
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
        services.AddSingleton<IEventPublisher, KafkaEventPublisher>();

        AddApplicationHandlers(services);

        return services;
    }

    public static IServiceCollection AddTransactionsValidatedConsumer(
        this IServiceCollection services
    )
    {
        services.AddHostedService<TransactionsValidatedConsumer>();
        return services;
    }

    private static void AddApplicationHandlers(IServiceCollection services)
    {
        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(typeof(CreateTransactionCommand).Assembly)
        );

        services.AddValidatorsFromAssembly(typeof(CreateTransactionCommandValidator).Assembly);
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
    }
}

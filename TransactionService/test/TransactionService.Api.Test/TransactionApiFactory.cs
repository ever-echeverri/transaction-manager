using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using TransactionService.Domain.Services.Messaging;
using TransactionService.Infrastructure.Messaging.Kafka.Subscriber;
using TransactionService.Infrastructure.Persistence;

namespace TransactionService.Api.Test;

public sealed class TransactionApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"transactions-api-tests-{Guid.NewGuid()}";

    public IEventPublisher PublisherMock { get; } = Substitute.For<IEventPublisher>();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<TransactionDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<TransactionDbContext>>();
            services.RemoveAll<TransactionDbContext>();
            services.AddDbContext<TransactionDbContext>(options =>
                options.UseInMemoryDatabase(_databaseName)
            );

            var consumer = services.FirstOrDefault(descriptor =>
                descriptor.ServiceType == typeof(IHostedService)
                && descriptor.ImplementationType == typeof(TransactionsValidatedConsumer)
            );
            if (consumer is not null)
                services.Remove(consumer);

            services.RemoveAll<IEventPublisher>();
            services.AddSingleton(PublisherMock);
        });
    }
}

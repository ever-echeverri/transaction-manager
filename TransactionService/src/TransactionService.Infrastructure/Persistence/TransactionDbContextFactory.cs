using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace TransactionService.Infrastructure.Persistence;

public sealed class TransactionDbContextFactory : IDesignTimeDbContextFactory<TransactionDbContext>
{
    public TransactionDbContext CreateDbContext(string[] args)
    {
        var basePath = ResolveAppSettingsBasePath();

        var configuration = new ConfigurationBuilder()
            .SetBasePath(basePath)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
            .AddJsonFile("appsettings.Development.json", optional: true, reloadOnChange: false)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                "ConnectionStrings:DefaultConnection is not configured. "
                    + "Set it in appsettings.json or with the ConnectionStrings__DefaultConnection environment variable."
            );

        var optionsBuilder = new DbContextOptionsBuilder<TransactionDbContext>();
        optionsBuilder.UseNpgsql(connectionString);

        return new TransactionDbContext(optionsBuilder.Options);
    }

    private static string ResolveAppSettingsBasePath()
    {
        if (File.Exists(Path.Combine(AppContext.BaseDirectory, "appsettings.json")))
            return AppContext.BaseDirectory;

        var directories = new List<string> { Directory.GetCurrentDirectory() };
        var assemblyDirectory = Path.GetDirectoryName(
            typeof(TransactionDbContextFactory).Assembly.Location
        );
        if (!string.IsNullOrWhiteSpace(assemblyDirectory))
            directories.Add(assemblyDirectory);

        foreach (var start in directories)
        {
            var current = new DirectoryInfo(start);
            while (current is not null)
            {
                var candidates = new[]
                {
                    Path.Combine(current.FullName, "appsettings.json"),
                    Path.Combine(
                        current.FullName,
                        "TransactionService.Api",
                        "appsettings.json"
                    ),
                    Path.Combine(
                        current.FullName,
                        "src",
                        "TransactionService.Api",
                        "appsettings.json"
                    ),
                    Path.Combine(
                        current.FullName,
                        "TransactionService",
                        "src",
                        "TransactionService.Api",
                        "appsettings.json"
                    ),
                };

                foreach (var candidate in candidates)
                {
                    if (File.Exists(candidate))
                        return Path.GetDirectoryName(candidate)!;
                }

                current = current.Parent;
            }
        }

        throw new InvalidOperationException(
            "appsettings.json was not found. Run the command from the TransactionService/ directory."
        );
    }
}

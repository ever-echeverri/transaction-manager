using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace AntiFraud.Worker.Persistence;

public sealed class AntiFraudDbContextFactory : IDesignTimeDbContextFactory<AntiFraudDbContext>
{
    public AntiFraudDbContext CreateDbContext(string[] args)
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

        var optionsBuilder = new DbContextOptionsBuilder<AntiFraudDbContext>();
        optionsBuilder.UseNpgsql(connectionString);

        return new AntiFraudDbContext(optionsBuilder.Options);
    }

    private static string ResolveAppSettingsBasePath()
    {
        if (File.Exists(Path.Combine(AppContext.BaseDirectory, "appsettings.json")))
            return AppContext.BaseDirectory;

        var directories = new List<string> { Directory.GetCurrentDirectory() };
        var assemblyDirectory = Path.GetDirectoryName(
            typeof(AntiFraudDbContextFactory).Assembly.Location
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
                    Path.Combine(current.FullName, "AntiFraud.Worker", "appsettings.json"),
                    Path.Combine(
                        current.FullName,
                        "src",
                        "AntiFraud.Worker",
                        "appsettings.json"
                    ),
                    Path.Combine(
                        current.FullName,
                        "AntiFraudService",
                        "src",
                        "AntiFraud.Worker",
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
            "appsettings.json was not found. Run the command from the AntiFraudService/ directory."
        );
    }
}

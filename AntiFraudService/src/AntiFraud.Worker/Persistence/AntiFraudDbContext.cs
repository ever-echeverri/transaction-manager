using AntiFraud.Worker.Domain.Entities.FraudAssessment;
using Microsoft.EntityFrameworkCore;

namespace AntiFraud.Worker.Persistence;

public sealed class AntiFraudDbContext : DbContext
{
    public AntiFraudDbContext(DbContextOptions<AntiFraudDbContext> options)
        : base(options) { }

    public DbSet<FraudAssessment> FraudAssessments => Set<FraudAssessment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AntiFraudDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}

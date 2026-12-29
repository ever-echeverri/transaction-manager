using AntiFraud.Worker.Domain.Repositories;

namespace AntiFraud.Worker.Persistence.Repositories;

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly AntiFraudDbContext _context;

    public UnitOfWork(AntiFraudDbContext context)
    {
        _context = context;
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
}

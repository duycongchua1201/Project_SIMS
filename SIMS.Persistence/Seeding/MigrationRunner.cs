using Microsoft.EntityFrameworkCore;
using SIMS.Persistence.Data;

namespace SIMS.Persistence.Seeding;

public sealed class MigrationRunner
{
    private readonly ApplicationDbContext _context;

    public MigrationRunner(ApplicationDbContext context) => _context = context;

    public Task RunAsync(CancellationToken cancellationToken = default) =>
        _context.Database.MigrateAsync(cancellationToken);
}

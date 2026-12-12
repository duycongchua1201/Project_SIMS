using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SIMS.Persistence.Seeding;

namespace SIMS.Infrastructure;

internal sealed class DatabaseInitializationHostedService : IHostedService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<DatabaseInitializationHostedService> _logger;

    public DatabaseInitializationHostedService(
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        ILogger<DatabaseInitializationHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var services = scope.ServiceProvider;

        if (_configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup"))
        {
            await services.GetRequiredService<MigrationRunner>().RunAsync(cancellationToken);
            _logger.LogInformation("Database migrations were applied during startup by configuration opt-in.");
        }

        var enableDemoData = _configuration.GetValue<bool>("Seeding:EnableDemoData");
        var userIds = await services.GetRequiredService<IdentitySeeder>()
            .SeedAsync(enableDemoData);

        if (enableDemoData)
            await services.GetRequiredService<DemoDataSeeder>().SeedAsync(userIds, cancellationToken);

        _logger.LogInformation("Database initialization completed.");
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using SIMS.Application.Interfaces;
using SIMS.Persistence;
using SIMS.Persistence.Seeding;

namespace SIMS.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, IConfiguration configuration)
    {
        services.AddPersistence(configuration);
        services.Configure<DemoSeedOptions>(configuration.GetSection("DemoSeed"));
        services.AddScoped<IStudentCsvImportService, StudentCsvImportService>();
        services.AddScoped<ICsvDataService, CsvDataService>();
        services.AddScoped<MigrationRunner>();
        services.AddScoped<IdentitySeeder>();
        services.AddScoped<DemoDataSeeder>();
        services.AddHostedService<DatabaseInitializationHostedService>();
        return services;
    }
}
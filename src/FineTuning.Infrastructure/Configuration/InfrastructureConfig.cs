namespace FineTuning.Infrastructure.Configuration;

using FineTuning.Application.Services;
using FineTuning.Domain.Interfaces;
using FineTuning.Infrastructure.Persistence;
using FineTuning.Infrastructure.Repositories;
using FineTuning.Infrastructure.Training;
using Microsoft.EntityFrameworkCore;

public static class InfrastructureConfig
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, IConfiguration config)
    {
        var dbPath = config["Database:Path"] ?? "/data/finetuning.db";
        Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);

        services.AddDbContext<FineTuningDbContext>(o =>
            o.UseSqlite($"Data Source={dbPath}"));

        services.AddScoped<IJobRepository,     JobRepository>();
        services.AddScoped<IDatasetRepository, DatasetRepository>();
        services.AddSingleton<ITrainingOrchestrator, TrainingOrchestrator>();
        services.AddHttpClient();

        return services;
    }

    public static IApplicationBuilder MigrateDb(this IApplicationBuilder app)
    {
        using var scope = app.ApplicationServices.CreateScope();
        scope.ServiceProvider.GetRequiredService<FineTuningDbContext>()
             .Database.EnsureCreated();
        return app;
    }
}

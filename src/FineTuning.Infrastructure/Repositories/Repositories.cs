namespace FineTuning.Infrastructure.Repositories;

using FineTuning.Domain.Entities;
using FineTuning.Domain.Interfaces;
using FineTuning.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

public class JobRepository(FineTuningDbContext db) : IJobRepository
{
    public Task<FineTuningJob?> GetByIdAsync(string id, CancellationToken ct = default)
        => db.Jobs.FirstOrDefaultAsync(j => j.Id == id, ct);

    public Task<List<FineTuningJob>> GetAllAsync(CancellationToken ct = default)
        => db.Jobs.OrderByDescending(j => j.CreatedAt).ToListAsync(ct);

    public async Task AddAsync(FineTuningJob job, CancellationToken ct = default)
        => await db.Jobs.AddAsync(job, ct);

    public Task UpdateAsync(FineTuningJob job, CancellationToken ct = default)
    {
        db.Jobs.Update(job);
        return Task.CompletedTask;
    }

    public Task SaveAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}

public class DatasetRepository(FineTuningDbContext db) : IDatasetRepository
{
    public Task<TrainingDataset?> GetByIdAsync(string id, CancellationToken ct = default)
        => db.Datasets.FirstOrDefaultAsync(d => d.Id == id, ct);

    public Task<List<TrainingDataset>> GetAllAsync(CancellationToken ct = default)
        => db.Datasets.OrderByDescending(d => d.CreatedAt).ToListAsync(ct);

    public async Task AddAsync(TrainingDataset ds, CancellationToken ct = default)
        => await db.Datasets.AddAsync(ds, ct);

    public Task SaveAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}

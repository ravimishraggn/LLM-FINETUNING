namespace FineTuning.Domain.Interfaces;

using FineTuning.Domain.Entities;

public interface IJobRepository
{
    Task<FineTuningJob?> GetByIdAsync(string id, CancellationToken ct = default);
    Task<List<FineTuningJob>> GetAllAsync(CancellationToken ct = default);
    Task AddAsync(FineTuningJob job, CancellationToken ct = default);
    Task UpdateAsync(FineTuningJob job, CancellationToken ct = default);
    Task SaveAsync(CancellationToken ct = default);
}

public interface IDatasetRepository
{
    Task<TrainingDataset?> GetByIdAsync(string id, CancellationToken ct = default);
    Task<List<TrainingDataset>> GetAllAsync(CancellationToken ct = default);
    Task AddAsync(TrainingDataset ds, CancellationToken ct = default);
    Task SaveAsync(CancellationToken ct = default);
}

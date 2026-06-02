namespace FineTuning.Application.Services;

using System.Text.Json;
using FineTuning.Application.DTOs;
using FineTuning.Domain.Entities;
using FineTuning.Domain.Interfaces;

public interface IDatasetService
{
    Task<DatasetSummaryDto> CreateAsync(CreateDatasetRequest req, CancellationToken ct = default);
    Task<List<DatasetSummaryDto>> ListAsync(CancellationToken ct = default);
    Task<DatasetSummaryDto?> GetAsync(string id, CancellationToken ct = default);
}

public class DatasetService(IDatasetRepository repo) : IDatasetService
{
    public async Task<DatasetSummaryDto> CreateAsync(CreateDatasetRequest req, CancellationToken ct = default)
    {
        var examples = req.Examples.Select(e => new TrainingExample { Input = e.Input, Output = e.Output }).ToList();
        var ds = new TrainingDataset
        {
            Name         = req.Name,
            Description  = req.Description,
            ExamplesJson = JsonSerializer.Serialize(examples),
            ExampleCount = examples.Count
        };
        await repo.AddAsync(ds, ct);
        await repo.SaveAsync(ct);
        return ToDto(ds);
    }

    public async Task<List<DatasetSummaryDto>> ListAsync(CancellationToken ct = default)
        => (await repo.GetAllAsync(ct)).Select(ToDto).ToList();

    public async Task<DatasetSummaryDto?> GetAsync(string id, CancellationToken ct = default)
    {
        var ds = await repo.GetByIdAsync(id, ct);
        return ds is null ? null : ToDto(ds);
    }

    private static DatasetSummaryDto ToDto(TrainingDataset ds) =>
        new(ds.Id, ds.Name, ds.Description, ds.ExampleCount, ds.CreatedAt);
}

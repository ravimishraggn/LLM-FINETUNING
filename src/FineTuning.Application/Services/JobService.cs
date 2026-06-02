namespace FineTuning.Application.Services;

using FineTuning.Application.DTOs;
using FineTuning.Domain.Entities;
using FineTuning.Domain.Enums;
using FineTuning.Domain.Interfaces;

public interface IJobService
{
    Task<JobDto> CreateAsync(CreateJobRequest req, CancellationToken ct = default);
    Task<JobDto?> GetAsync(string id, CancellationToken ct = default);
    Task<List<JobDto>> ListAsync(CancellationToken ct = default);
    Task<bool> CancelAsync(string id, CancellationToken ct = default);
}

public class JobService(
    IJobRepository     jobRepo,
    IDatasetRepository dsRepo,
    ITrainingOrchestrator orchestrator) : IJobService
{
    public async Task<JobDto> CreateAsync(CreateJobRequest req, CancellationToken ct = default)
    {
        var dataset = await dsRepo.GetByIdAsync(req.DatasetId, ct)
            ?? throw new ArgumentException($"Dataset '{req.DatasetId}' not found.");

        var job = new FineTuningJob
        {
            BaseModel       = req.BaseModel,
            DatasetId       = req.DatasetId,
            OutputModelName = req.OutputModelName,
            Technique       = req.Technique,
            Epochs          = req.Epochs,
            LoraRank        = req.LoraRank,
            LoraAlpha       = req.LoraAlpha,
            Status          = JobStatus.Pending
        };

        await jobRepo.AddAsync(job, ct);
        await jobRepo.SaveAsync(ct);

        // fire-and-forget — background execution
        _ = orchestrator.RunAsync(job.Id, dataset);

        return ToDto(job);
    }

    public async Task<JobDto?> GetAsync(string id, CancellationToken ct = default)
    {
        var j = await jobRepo.GetByIdAsync(id, ct);
        return j is null ? null : ToDto(j);
    }

    public async Task<List<JobDto>> ListAsync(CancellationToken ct = default)
        => (await jobRepo.GetAllAsync(ct)).Select(ToDto).ToList();

    public async Task<bool> CancelAsync(string id, CancellationToken ct = default)
    {
        var j = await jobRepo.GetByIdAsync(id, ct);
        if (j is null || j.Status is JobStatus.Completed or JobStatus.Failed or JobStatus.Cancelled)
            return false;
        j.Advance(JobStatus.Cancelled, j.ProgressPercent, "Cancelled by user");
        await jobRepo.UpdateAsync(j, ct);
        await jobRepo.SaveAsync(ct);
        return true;
    }

    private static JobDto ToDto(FineTuningJob j) => new(
        j.Id, j.BaseModel, j.OutputModelName, j.DatasetId,
        j.Technique.ToString(), j.Epochs,
        j.Status.ToString(), j.ProgressPercent,
        j.StatusMessage, j.ErrorDetail,
        j.CreatedAt, j.CompletedAt);
}

public interface ITrainingOrchestrator
{
    Task RunAsync(string jobId, TrainingDataset dataset);
}

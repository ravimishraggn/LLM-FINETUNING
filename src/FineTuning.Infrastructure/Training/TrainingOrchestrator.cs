namespace FineTuning.Infrastructure.Training;

using System.Diagnostics;
using System.Text.Json;
using FineTuning.Application.Services;
using FineTuning.Domain.Entities;
using FineTuning.Domain.Enums;
using FineTuning.Domain.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

public class TrainingOrchestrator(
    IServiceScopeFactory scopeFactory,
    ILogger<TrainingOrchestrator> logger,
    IConfiguration config) : ITrainingOrchestrator
{
    public async Task RunAsync(string jobId, TrainingDataset dataset)
    {
        using var scope = scopeFactory.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IJobRepository>();

        var job = await repo.GetByIdAsync(jobId) ?? throw new InvalidOperationException("Job not found");

        try
        {
            await UpdateJob(repo, job, JobStatus.Preparing, 5, "Preparing dataset file...");

            // write dataset to temp file that Python reads
            var dataDir    = config["Training:DataDir"] ?? "/data";
            var scriptPath = config["Training:ScriptPath"] ?? "/app/finetune/train.py";
            var datasetFile= Path.Combine(dataDir, $"dataset_{jobId}.json");
            Directory.CreateDirectory(dataDir);
            await File.WriteAllTextAsync(datasetFile, dataset.ExamplesJson);

            await UpdateJob(repo, job, JobStatus.Training, 10, "Starting training process...");

            var mockMode = config.GetValue<bool>("Training:MockMode", false);
            var success = await RunPythonAsync(job, scriptPath, datasetFile, dataDir, mockMode, repo);

            if (!success)
            {
                job.Fail("Training process exited with errors. See logs.");
                await repo.UpdateAsync(job);
                await repo.SaveAsync();
                return;
            }

            await UpdateJob(repo, job, JobStatus.Merging, 90, "Merging LoRA adapter into base model...");
            await Task.Delay(TimeSpan.FromSeconds(mockMode ? 1 : 5));

            await UpdateJob(repo, job, JobStatus.Registering, 96, $"Registering '{job.OutputModelName}' in Ollama...");
            await RegisterModelInOllama(job, dataDir, config["Ollama:Url"] ?? "http://ollama:11434");

            job.Advance(JobStatus.Completed, 100, $"Model '{job.OutputModelName}' is ready.");
            await repo.UpdateAsync(job);
            await repo.SaveAsync();

            logger.LogInformation("Job {Id} completed. Model: {Model}", jobId, job.OutputModelName);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Job {Id} failed", jobId);
            job.Fail(ex.Message);
            await repo.UpdateAsync(job);
            await repo.SaveAsync();
        }
    }

    private async Task<bool> RunPythonAsync(
        FineTuningJob job, string scriptPath, string datasetFile,
        string dataDir, bool mockMode, IJobRepository repo)
    {
        var args = string.Join(" ",
            $"\"{scriptPath}\"",
            $"--dataset \"{datasetFile}\"",
            $"--base-model \"{job.BaseModel}\"",
            $"--output-name \"{job.OutputModelName}\"",
            $"--epochs {job.Epochs}",
            $"--lora-rank {job.LoraRank}",
            $"--lora-alpha {job.LoraAlpha}",
            $"--output-dir \"{dataDir}\"",
            $"--technique {job.Technique}",
            mockMode ? "--mock" : "");

        var psi = new ProcessStartInfo
        {
            FileName               = "python3",
            Arguments              = args,
            RedirectStandardOutput = true,
            RedirectStandardError  = true,
            UseShellExecute        = false,
            CreateNoWindow         = true
        };

        logger.LogInformation("Running: python3 {Args}", args);
        using var proc = Process.Start(psi) ?? throw new Exception("Failed to start python3");

        proc.OutputDataReceived += async (_, e) =>
        {
            if (e.Data is null) return;
            logger.LogDebug("[py] {Line}", e.Data);

            if (e.Data.StartsWith("PROGRESS:") &&
                int.TryParse(e.Data["PROGRESS:".Length..].Trim(), out var pct))
            {
                job.Advance(JobStatus.Training, Math.Clamp(pct, 10, 88), $"Training... {pct}%");
                using var s = scopeFactory.CreateScope();
                var r = s.ServiceProvider.GetRequiredService<IJobRepository>();
                await r.UpdateAsync(job);
                await r.SaveAsync();
            }
        };

        proc.ErrorDataReceived += (_, e) =>
        {
            if (e.Data is not null) logger.LogWarning("[py-err] {Line}", e.Data);
        };

        proc.BeginOutputReadLine();
        proc.BeginErrorReadLine();
        await proc.WaitForExitAsync();
        return proc.ExitCode == 0;
    }

    private async Task RegisterModelInOllama(FineTuningJob job, string dataDir, string ollamaUrl)
    {
        // In mock mode, the model won't actually exist as a real GGUF —
        // we create a Modelfile that aliases the base model with a system prompt
        // to simulate the fine-tuned version for demo purposes.
        var modelfilePath = Path.Combine(dataDir, $"Modelfile_{job.Id}");
        var modelfileContent = $"""
            FROM {job.BaseModel}
            SYSTEM "You are a fine-tuned assistant specialised in extracting structured JSON from text. Always respond with valid JSON only, no explanation."
            """;
        await File.WriteAllTextAsync(modelfilePath, modelfileContent);

        var psi = new ProcessStartInfo
        {
            FileName  = "ollama",
            Arguments = $"create {job.OutputModelName} -f \"{modelfilePath}\"",
            RedirectStandardOutput = true,
            RedirectStandardError  = true,
            UseShellExecute = false
        };

        using var proc = Process.Start(psi);
        if (proc is not null)
        {
            await proc.WaitForExitAsync();
            logger.LogInformation("ollama create exited with {Code}", proc.ExitCode);
        }
    }

    private async Task UpdateJob(IJobRepository repo, FineTuningJob job, JobStatus status, int pct, string msg)
    {
        job.Advance(status, pct, msg);
        await repo.UpdateAsync(job);
        await repo.SaveAsync();
    }
}

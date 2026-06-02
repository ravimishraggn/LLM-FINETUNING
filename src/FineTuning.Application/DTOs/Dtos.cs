namespace FineTuning.Application.DTOs;

using System.ComponentModel.DataAnnotations;
using FineTuning.Domain.Enums;

// ── Dataset DTOs ─────────────────────────────────────────
public class TrainingExampleDto
{
    [Required] public string Input  { get; set; } = string.Empty;
    [Required] public string Output { get; set; } = string.Empty;
}

public class CreateDatasetRequest
{
    [Required] public string Name        { get; set; } = string.Empty;
    public string Description            { get; set; } = string.Empty;
    [Required][MinLength(5)]
    public List<TrainingExampleDto> Examples { get; set; } = new();
}

public record DatasetSummaryDto(
    string Id, string Name, string Description, int ExampleCount, DateTime CreatedAt);

// ── Job DTOs ──────────────────────────────────────────────
public class CreateJobRequest
{
    [Required] public string BaseModel       { get; set; } = string.Empty;
    [Required] public string DatasetId       { get; set; } = string.Empty;
    [Required] public string OutputModelName { get; set; } = string.Empty;
    public FineTuneTechnique Technique       { get; set; } = FineTuneTechnique.QLoRA;
    public int   Epochs    { get; set; } = 3;
    public int   LoraRank  { get; set; } = 16;
    public float LoraAlpha { get; set; } = 32;
}

public record JobDto(
    string Id,
    string BaseModel,
    string OutputModelName,
    string DatasetId,
    string Technique,
    int Epochs,
    string Status,
    int ProgressPercent,
    string? StatusMessage,
    string? ErrorDetail,
    DateTime CreatedAt,
    DateTime? CompletedAt);

// ── Benchmark DTOs ────────────────────────────────────────
public class BenchmarkRequest
{
    [Required] public string  BaseModel      { get; set; } = string.Empty;
    public string?            FineTunedModel { get; set; }
    [Required] public string  OllamaUrl      { get; set; } = string.Empty;
    public int                Shots          { get; set; } = 10;
}

public record BenchmarkResultDto(
    string Prompt,
    string BaseResponse,
    bool   BaseIsValidJson,
    string? FineTunedResponse,
    bool?   FineTunedIsValidJson);

public record BenchmarkReportDto(
    string BaseModel,
    string? FineTunedModel,
    int TotalShots,
    int BaseValidJsonCount,
    double BaseAccuracyPct,
    int? FineTunedValidJsonCount,
    double? FineTunedAccuracyPct,
    double? ImprovementPct,
    List<BenchmarkResultDto> Results);

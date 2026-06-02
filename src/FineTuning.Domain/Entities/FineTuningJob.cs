namespace FineTuning.Domain.Entities;

using FineTuning.Domain.Enums;

public class FineTuningJob
{
    public string           Id               { get; set; } = Guid.NewGuid().ToString("N");
    public string           BaseModel        { get; set; } = string.Empty;
    public string           OutputModelName  { get; set; } = string.Empty;
    public string           DatasetId        { get; set; } = string.Empty;
    public FineTuneTechnique Technique       { get; set; } = FineTuneTechnique.QLoRA;
    public int              Epochs           { get; set; } = 3;
    public int              LoraRank         { get; set; } = 16;
    public float            LoraAlpha        { get; set; } = 32;
    public JobStatus        Status           { get; set; } = JobStatus.Pending;
    public int              ProgressPercent  { get; set; }
    public string?          StatusMessage    { get; set; }
    public string?          ErrorDetail      { get; set; }
    public DateTime         CreatedAt        { get; set; } = DateTime.UtcNow;
    public DateTime         UpdatedAt        { get; set; } = DateTime.UtcNow;
    public DateTime?        CompletedAt      { get; set; }

    public void Advance(JobStatus status, int pct, string? msg = null)
    {
        Status          = status;
        ProgressPercent = pct;
        StatusMessage   = msg;
        UpdatedAt       = DateTime.UtcNow;
        if (status is JobStatus.Completed or JobStatus.Failed or JobStatus.Cancelled)
            CompletedAt = (DateTime?)DateTime.UtcNow;
    }

    public void Fail(string error)
    {
        Status      = JobStatus.Failed;
        ErrorDetail = error;
        UpdatedAt   = DateTime.UtcNow;
        CompletedAt = DateTime.UtcNow;
    }
}

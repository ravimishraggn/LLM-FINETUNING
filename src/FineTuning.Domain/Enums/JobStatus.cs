namespace FineTuning.Domain.Enums;

public enum JobStatus
{
    Pending    = 0,
    Preparing  = 1,
    Training   = 2,
    Merging    = 3,
    Registering= 4,
    Completed  = 5,
    Failed     = 6,
    Cancelled  = 7
}

public enum FineTuneTechnique { LoRA, QLoRA }

namespace FineTuning.Domain.Entities;

public class TrainingExample
{
    public string Input  { get; set; } = string.Empty;
    public string Output { get; set; } = string.Empty;
}

public class TrainingDataset
{
    public string Id          { get; set; } = Guid.NewGuid().ToString("N");
    public string Name        { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string ExamplesJson{ get; set; } = "[]";  // serialised List<TrainingExample>
    public int    ExampleCount{ get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

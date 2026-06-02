namespace FineTuning.Infrastructure.Persistence;

using FineTuning.Domain.Entities;
using Microsoft.EntityFrameworkCore;

public class FineTuningDbContext(DbContextOptions<FineTuningDbContext> options) : DbContext(options)
{
    public DbSet<FineTuningJob>   Jobs     { get; set; }
    public DbSet<TrainingDataset> Datasets { get; set; }

    protected override void OnModelCreating(ModelBuilder m)
    {
        m.Entity<FineTuningJob>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Status).HasConversion<int>();
            e.Property(x => x.Technique).HasConversion<int>();
        });

        m.Entity<TrainingDataset>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.ExamplesJson).HasColumnType("TEXT");
        });
    }
}

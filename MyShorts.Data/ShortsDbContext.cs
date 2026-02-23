using Microsoft.EntityFrameworkCore;
using MyShorts.Data.Entities;

namespace MyShorts.Data;

public class ShortsDbContext : DbContext
{
    public ShortsDbContext(DbContextOptions<ShortsDbContext> options) : base(options) { }

    public DbSet<Video> Videos => Set<Video>();
    public DbSet<Job> Jobs => Set<Job>();
    public DbSet<Derivative> Derivatives => Set<Derivative>();
    public DbSet<Label> Labels => Set<Label>();
    public DbSet<Feedback> Feedbacks => Set<Feedback>();
    public DbSet<ModelVersion> ModelVersions => Set<ModelVersion>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Video
        modelBuilder.Entity<Video>(e =>
        {
            e.HasIndex(v => v.Status);
            e.HasIndex(v => v.UploadedAtUtc);
            e.HasIndex(v => v.Tags);
        });

        // Job
        modelBuilder.Entity<Job>(e =>
        {
            e.HasIndex(j => j.Status);
            e.HasIndex(j => new { j.Status, j.CreatedAtUtc });
            e.HasOne(j => j.Video)
             .WithMany(v => v.Jobs)
             .HasForeignKey(j => j.VideoId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // Derivative
        modelBuilder.Entity<Derivative>(e =>
        {
            e.HasIndex(d => new { d.VideoId, d.Type });
            e.HasOne(d => d.Video)
             .WithMany(v => v.Derivatives)
             .HasForeignKey(d => d.VideoId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // Label
        modelBuilder.Entity<Label>(e =>
        {
            e.HasIndex(l => new { l.VideoId, l.Name });
            e.HasIndex(l => l.Category);
            e.HasOne(l => l.Video)
             .WithMany(v => v.Labels)
             .HasForeignKey(l => l.VideoId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // Feedback
        modelBuilder.Entity<Feedback>(e =>
        {
            e.HasIndex(f => new { f.VideoId, f.Type });
            e.HasOne(f => f.Video)
             .WithMany(v => v.Feedbacks)
             .HasForeignKey(f => f.VideoId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // ModelVersion
        modelBuilder.Entity<ModelVersion>(e =>
        {
            e.HasIndex(m => new { m.Name, m.Version }).IsUnique();
            e.HasIndex(m => m.IsActive);
        });

        SeedData(modelBuilder);
    }

    private static void SeedData(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ModelVersion>().HasData(
            new ModelVersion
            {
                Id = Guid.Parse("a1b2c3d4-0001-0001-0001-000000000001"),
                Name = "TagClassifier",
                Version = "1.0.0-baseline",
                Type = ModelType.TagClassifier,
                IsActive = true,
                Notes = "Built-in heuristic tag classifier — no ONNX model required.",
                TrainingSamples = 0,
                FeedbackSamplesUsed = 0
            },
            new ModelVersion
            {
                Id = Guid.Parse("a1b2c3d4-0001-0001-0001-000000000002"),
                Name = "ViralityPredictor",
                Version = "1.0.0-baseline",
                Type = ModelType.ViralityPredictor,
                IsActive = true,
                Notes = "Built-in heuristic virality scorer — no ONNX model required.",
                TrainingSamples = 0,
                FeedbackSamplesUsed = 0
            },
            new ModelVersion
            {
                Id = Guid.Parse("a1b2c3d4-0001-0001-0001-000000000003"),
                Name = "EngagementScorer",
                Version = "1.0.0-baseline",
                Type = ModelType.EngagementScorer,
                IsActive = true,
                Notes = "Built-in engagement heuristic scorer.",
                TrainingSamples = 0,
                FeedbackSamplesUsed = 0
            }
        );
    }
}

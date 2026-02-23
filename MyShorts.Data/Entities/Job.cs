using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MyShorts.Data.Entities;

public class Job
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [ForeignKey(nameof(Video))]
    public Guid VideoId { get; set; }

    public Video Video { get; set; } = null!;

    public JobType Type { get; set; }

    public JobStatus Status { get; set; } = JobStatus.Pending;

    [MaxLength(2048)]
    public string? ErrorMessage { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? StartedAtUtc { get; set; }

    public DateTime? CompletedAtUtc { get; set; }

    public int RetryCount { get; set; }

    public int MaxRetries { get; set; } = 3;

    [MaxLength(128)]
    public string? ModelVersionUsed { get; set; }
}

public enum JobType
{
    Transcode = 0,
    ExtractThumbnails = 1,
    ExtractKeyframes = 2,
    ExtractHighlights = 3,
    GenerateTags = 4,
    ViralityScore = 5,
    AudioTranscription = 6,
    ObjectDetection = 7,
    FullPipeline = 8
}

public enum JobStatus
{
    Pending = 0,
    Running = 1,
    Completed = 2,
    Failed = 3,
    Cancelled = 4
}

using System.ComponentModel.DataAnnotations;

namespace MyShorts.Data.Entities;

public class Video
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required, MaxLength(256)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(1024)]
    public string? Description { get; set; }

    [MaxLength(512)]
    public string Tags { get; set; } = string.Empty;

    [Required, MaxLength(512)]
    public string OriginalFileName { get; set; } = string.Empty;

    [Required, MaxLength(1024)]
    public string StoragePath { get; set; } = string.Empty;

    public long FileSizeBytes { get; set; }

    public double DurationSeconds { get; set; }

    public int Width { get; set; }

    public int Height { get; set; }

    [MaxLength(32)]
    public string? ContentType { get; set; }

    public DateTime UploadedAtUtc { get; set; } = DateTime.UtcNow;

    public VideoStatus Status { get; set; } = VideoStatus.Uploaded;

    // Navigation properties
    public ICollection<Job> Jobs { get; set; } = new List<Job>();
    public ICollection<Derivative> Derivatives { get; set; } = new List<Derivative>();
    public ICollection<Label> Labels { get; set; } = new List<Label>();
    public ICollection<Feedback> Feedbacks { get; set; } = new List<Feedback>();
}

public enum VideoStatus
{
    Uploaded = 0,
    Queued = 1,
    Processing = 2,
    Analyzed = 3,
    Failed = 4,
    Archived = 5
}

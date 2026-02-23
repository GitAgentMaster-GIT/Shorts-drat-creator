using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MyShorts.Data.Entities;

public class Derivative
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [ForeignKey(nameof(Video))]
    public Guid VideoId { get; set; }

    public Video Video { get; set; } = null!;

    public DerivativeType Type { get; set; }

    [Required, MaxLength(1024)]
    public string StoragePath { get; set; } = string.Empty;

    [MaxLength(32)]
    public string? ContentType { get; set; }

    public long FileSizeBytes { get; set; }

    public double StartTimeSeconds { get; set; }

    public double EndTimeSeconds { get; set; }

    public int Width { get; set; }

    public int Height { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public enum DerivativeType
{
    Thumbnail = 0,
    Keyframe = 1,
    Highlight = 2,
    TranscodedClip = 3,
    AudioTrack = 4,
    Transcript = 5
}

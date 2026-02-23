using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MyShorts.Data.Entities;

public class Label
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [ForeignKey(nameof(Video))]
    public Guid VideoId { get; set; }

    public Video Video { get; set; } = null!;

    [Required, MaxLength(128)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(64)]
    public string Category { get; set; } = string.Empty;

    public float Confidence { get; set; }

    public LabelSource Source { get; set; }

    [MaxLength(128)]
    public string? ModelVersion { get; set; }

    public double? TimestampSeconds { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public enum LabelSource
{
    AutoML = 0,
    UserProvided = 1,
    ExternalApi = 2,
    Corrected = 3
}

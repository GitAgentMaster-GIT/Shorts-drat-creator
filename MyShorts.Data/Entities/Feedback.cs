using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MyShorts.Data.Entities;

public class Feedback
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [ForeignKey(nameof(Video))]
    public Guid VideoId { get; set; }

    public Video Video { get; set; } = null!;

    public FeedbackType Type { get; set; }

    public bool Accepted { get; set; }

    [MaxLength(1024)]
    public string? Comment { get; set; }

    public float? UserRating { get; set; }

    [MaxLength(256)]
    public string? ReferenceField { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public enum FeedbackType
{
    TagAccuracy = 0,
    HighlightQuality = 1,
    ViralityPrediction = 2,
    OverallQuality = 3,
    TranscriptAccuracy = 4,
    ContentSuggestion = 5
}

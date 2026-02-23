using System.ComponentModel.DataAnnotations;

namespace MyShorts.Data.Entities;

public class ModelVersion
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required, MaxLength(128)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(64)]
    public string Version { get; set; } = string.Empty;

    public ModelType Type { get; set; }

    [MaxLength(1024)]
    public string? OnnxModelPath { get; set; }

    [MaxLength(512)]
    public string? ExternalEndpoint { get; set; }

    public float? Accuracy { get; set; }

    public float? F1Score { get; set; }

    public int TrainingSamples { get; set; }

    public int FeedbackSamplesUsed { get; set; }

    public bool IsActive { get; set; }

    [MaxLength(2048)]
    public string? Notes { get; set; }

    public DateTime TrainedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public enum ModelType
{
    TagClassifier = 0,
    ViralityPredictor = 1,
    ObjectDetector = 2,
    AudioTranscriber = 3,
    HighlightDetector = 4,
    EngagementScorer = 5,
    ContentSafety = 6
}

namespace MyShorts.API.DTOs;

public class VideoUploadResponse
{
    public Guid VideoId { get; set; }
    public Guid JobId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}

public class VideoDetailResponse
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Tags { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public double DurationSeconds { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime UploadedAtUtc { get; set; }
    public List<DerivativeDto> Derivatives { get; set; } = new();
    public List<LabelDto> Labels { get; set; } = new();
    public List<JobDto> Jobs { get; set; } = new();
    public List<FeedbackDto> Feedbacks { get; set; } = new();
}

public class VideoListResponse
{
    public List<VideoSummaryDto> Videos { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}

public class VideoSummaryDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Tags { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public double DurationSeconds { get; set; }
    public DateTime UploadedAtUtc { get; set; }
    public int LabelCount { get; set; }
    public int DerivativeCount { get; set; }
}

public class DerivativeDto
{
    public Guid Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public string StoragePath { get; set; } = string.Empty;
    public double StartTimeSeconds { get; set; }
    public double EndTimeSeconds { get; set; }
}

public class LabelDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public float Confidence { get; set; }
    public string Source { get; set; } = string.Empty;
}

public class JobDto
{
    public Guid Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public string? ErrorMessage { get; set; }
}

public class FeedbackDto
{
    public Guid Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public bool Accepted { get; set; }
    public float? UserRating { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public class SubmitFeedbackRequest
{
    public Guid VideoId { get; set; }
    public string Type { get; set; } = string.Empty;
    public bool Accepted { get; set; }
    public float? UserRating { get; set; }
    public string? Comment { get; set; }
    public List<string>? CorrectedTags { get; set; }
}

public class DashboardResponse
{
    public int TotalVideos { get; set; }
    public Dictionary<string, int> StatusCounts { get; set; } = new();
    public int TotalFeedback { get; set; }
    public ModelEvaluationDto ModelEvaluation { get; set; } = new();
    public Dictionary<string, int> TopTags { get; set; } = new();
}

public class ModelEvaluationDto
{
    public int TotalFeedbackSamples { get; set; }
    public float TagAccuracyRating { get; set; }
    public float ViralityAccuracyRating { get; set; }
    public float HighlightQualityRating { get; set; }
    public float OverallRating { get; set; }
    public bool ReadyForRetraining { get; set; }
    public string RecommendedAction { get; set; } = string.Empty;
}

public class ModelVersionDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public float? Accuracy { get; set; }
    public float? F1Score { get; set; }
    public int TrainingSamples { get; set; }
    public int FeedbackSamplesUsed { get; set; }
    public bool IsActive { get; set; }
    public DateTime TrainedAtUtc { get; set; }
}

public class AnalysisResultDto
{
    public List<LabelDto> Tags { get; set; } = new();
    public float ViralityScore { get; set; }
    public float EngagementScore { get; set; }
    public List<HighlightDto> SuggestedHighlights { get; set; } = new();
    public SafetyDto Safety { get; set; } = new();
    public string ModelVersion { get; set; } = string.Empty;
    public double InferenceTimeMs { get; set; }
}

public class HighlightDto
{
    public double StartSeconds { get; set; }
    public double EndSeconds { get; set; }
    public float Score { get; set; }
    public string Reason { get; set; } = string.Empty;
}

public class SafetyDto
{
    public bool IsSafe { get; set; }
    public float SafetyScore { get; set; }
    public List<string> Flags { get; set; } = new();
}

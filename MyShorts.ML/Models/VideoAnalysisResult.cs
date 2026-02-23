namespace MyShorts.ML.Models;

public class VideoAnalysisResult
{
    public List<TagPrediction> Tags { get; set; } = new();
    public float ViralityScore { get; set; }
    public float EngagementScore { get; set; }
    public List<HighlightSegment> SuggestedHighlights { get; set; } = new();
    public string? TranscriptText { get; set; }
    public List<DetectedObject> DetectedObjects { get; set; } = new();
    public ContentSafetyResult Safety { get; set; } = new();
    public string ModelVersionUsed { get; set; } = string.Empty;
    public double InferenceTimeMs { get; set; }
}

public class TagPrediction
{
    public string Tag { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public float Confidence { get; set; }
}

public class HighlightSegment
{
    public double StartSeconds { get; set; }
    public double EndSeconds { get; set; }
    public float Score { get; set; }
    public string Reason { get; set; } = string.Empty;
}

public class DetectedObject
{
    public string Label { get; set; } = string.Empty;
    public float Confidence { get; set; }
    public double TimestampSeconds { get; set; }
    public BoundingBox? Box { get; set; }
}

public class BoundingBox
{
    public float X { get; set; }
    public float Y { get; set; }
    public float Width { get; set; }
    public float Height { get; set; }
}

public class ContentSafetyResult
{
    public bool IsSafe { get; set; } = true;
    public List<string> Flags { get; set; } = new();
    public float SafetyScore { get; set; } = 1.0f;
}

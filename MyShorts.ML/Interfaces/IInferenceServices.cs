using MyShorts.ML.Models;

namespace MyShorts.ML.Interfaces;

public interface IVideoAnalyzer
{
    Task<VideoAnalysisResult> AnalyzeAsync(VideoMetadata metadata, CancellationToken ct = default);
}

public interface ITagPredictor
{
    Task<List<TagPrediction>> PredictTagsAsync(VideoMetadata metadata, CancellationToken ct = default);
}

public interface IViralityScorer
{
    Task<float> ScoreAsync(VideoMetadata metadata, List<TagPrediction> tags, CancellationToken ct = default);
}

public interface IHighlightDetector
{
    Task<List<HighlightSegment>> DetectHighlightsAsync(VideoMetadata metadata, CancellationToken ct = default);
}

public interface IObjectDetector
{
    Task<List<DetectedObject>> DetectObjectsAsync(string imagePath, double timestampSeconds, CancellationToken ct = default);
}

public interface IContentSafetyChecker
{
    Task<ContentSafetyResult> CheckSafetyAsync(VideoMetadata metadata, List<TagPrediction> tags, CancellationToken ct = default);
}

public interface IOnnxModelRunner
{
    bool IsModelLoaded { get; }
    Task LoadModelAsync(string modelPath, CancellationToken ct = default);
    Task<float[]> RunInferenceAsync(float[] inputTensor, int[] dimensions, CancellationToken ct = default);
    void Dispose();
}

using System.Diagnostics;
using MyShorts.ML.Interfaces;
using MyShorts.ML.Models;

namespace MyShorts.ML.Services;

public class VideoAnalyzer : IVideoAnalyzer
{
    private readonly ITagPredictor _tagPredictor;
    private readonly IViralityScorer _viralityScorer;
    private readonly IHighlightDetector _highlightDetector;
    private readonly IContentSafetyChecker _safetyChecker;

    public VideoAnalyzer(
        ITagPredictor tagPredictor,
        IViralityScorer viralityScorer,
        IHighlightDetector highlightDetector,
        IContentSafetyChecker safetyChecker)
    {
        _tagPredictor = tagPredictor;
        _viralityScorer = viralityScorer;
        _highlightDetector = highlightDetector;
        _safetyChecker = safetyChecker;
    }

    public async Task<VideoAnalysisResult> AnalyzeAsync(VideoMetadata metadata, CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        var result = new VideoAnalysisResult();

        // Run tag prediction
        result.Tags = await _tagPredictor.PredictTagsAsync(metadata, ct);

        // Run virality scoring with tags context
        result.ViralityScore = await _viralityScorer.ScoreAsync(metadata, result.Tags, ct);

        // Engagement score — composite of multiple signals
        result.EngagementScore = ComputeEngagementScore(metadata, result.Tags, result.ViralityScore);

        // Detect highlight segments
        result.SuggestedHighlights = await _highlightDetector.DetectHighlightsAsync(metadata, ct);

        // Content safety check
        result.Safety = await _safetyChecker.CheckSafetyAsync(metadata, result.Tags, ct);

        sw.Stop();
        result.InferenceTimeMs = sw.Elapsed.TotalMilliseconds;
        result.ModelVersionUsed = "1.0.0-baseline-heuristic";

        return result;
    }

    private static float ComputeEngagementScore(VideoMetadata metadata, List<TagPrediction> tags, float viralityScore)
    {
        float engagement = viralityScore * 0.4f;

        // Tag richness factor
        var tagCount = tags.Count;
        engagement += Math.Min(tagCount * 0.03f, 0.2f);

        // Average tag confidence
        if (tags.Count > 0)
            engagement += tags.Average(t => t.Confidence) * 0.15f;

        // Duration optimization factor (15-30s optimal)
        var durationFactor = metadata.DurationSeconds switch
        {
            >= 10 and <= 15 => 0.15f,
            > 15 and <= 30 => 0.12f,
            > 30 and <= 60 => 0.08f,
            _ => 0.03f
        };
        engagement += durationFactor;

        // Quality factor
        if (metadata.Height >= 1080) engagement += 0.05f;

        return Math.Clamp(engagement, 0f, 1f);
    }
}

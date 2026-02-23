using MyShorts.ML.Models;
using MyShorts.ML.Services;

namespace MyShorts.Tests.ML;

public class VideoAnalyzerTests
{
    private readonly VideoAnalyzer _analyzer;

    public VideoAnalyzerTests()
    {
        _analyzer = new VideoAnalyzer(
            new HeuristicTagPredictor(),
            new HeuristicViralityScorer(),
            new HeuristicHighlightDetector(),
            new HeuristicContentSafetyChecker());
    }

    [Fact]
    public async Task AnalyzeAsync_CompletePipeline_ReturnsAllFields()
    {
        var metadata = new VideoMetadata
        {
            VideoId = Guid.NewGuid(),
            FilePath = "/test/video.mp4",
            OriginalFileName = "funny_dance_video.mp4",
            Title = "Epic funny dance compilation",
            Tags = "comedy,dance,music",
            DurationSeconds = 20,
            Width = 1080,
            Height = 1920,
            FileSizeBytes = 10_000_000
        };

        var result = await _analyzer.AnalyzeAsync(metadata);

        Assert.NotNull(result);
        Assert.NotEmpty(result.Tags);
        Assert.InRange(result.ViralityScore, 0f, 1f);
        Assert.InRange(result.EngagementScore, 0f, 1f);
        Assert.NotEmpty(result.SuggestedHighlights);
        Assert.NotNull(result.Safety);
        Assert.True(result.Safety.IsSafe);
        Assert.True(result.InferenceTimeMs >= 0);
        Assert.NotEmpty(result.ModelVersionUsed);
    }

    [Fact]
    public async Task AnalyzeAsync_UnsafeContent_FlagsSafety()
    {
        var metadata = new VideoMetadata
        {
            VideoId = Guid.NewGuid(),
            FilePath = "/test/video.mp4",
            OriginalFileName = "video.mp4",
            Title = "violence and gore compilation",
            Tags = "explicit",
            DurationSeconds = 30,
            Width = 1080,
            Height = 1920,
            FileSizeBytes = 5_000_000
        };

        var result = await _analyzer.AnalyzeAsync(metadata);

        Assert.False(result.Safety.IsSafe);
        Assert.NotEmpty(result.Safety.Flags);
        Assert.True(result.Safety.SafetyScore < 1.0f);
    }

    [Fact]
    public async Task AnalyzeAsync_HighViralityScenario_HighScores()
    {
        var metadata = new VideoMetadata
        {
            VideoId = Guid.NewGuid(),
            FilePath = "/test/video.mp4",
            OriginalFileName = "cute_puppy_asmr.mp4",
            Title = "Adorable puppy ASMR relaxing video!",
            Tags = "asmr,pets,cute,puppy",
            DurationSeconds = 15,
            Width = 1080,
            Height = 1920,
            FileSizeBytes = 8_000_000
        };

        var result = await _analyzer.AnalyzeAsync(metadata);

        Assert.True(result.ViralityScore > 0.6f, $"Virality={result.ViralityScore:F3}");
        Assert.True(result.EngagementScore > 0.5f, $"Engagement={result.EngagementScore:F3}");
    }

    [Fact]
    public async Task AnalyzeAsync_MinimalMetadata_DoesNotThrow()
    {
        var metadata = new VideoMetadata
        {
            VideoId = Guid.NewGuid(),
            FilePath = "/test/video.mp4",
            OriginalFileName = "video.mp4"
        };

        var result = await _analyzer.AnalyzeAsync(metadata);

        Assert.NotNull(result);
        Assert.NotEmpty(result.Tags);
    }
}

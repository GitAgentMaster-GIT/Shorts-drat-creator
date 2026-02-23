using MyShorts.ML.Models;
using MyShorts.ML.Services;

namespace MyShorts.Tests.ML;

public class HeuristicHighlightDetectorTests
{
    private readonly HeuristicHighlightDetector _detector = new();

    [Fact]
    public async Task DetectHighlightsAsync_ShortVideo_ReturnsSingleFullClip()
    {
        var metadata = new VideoMetadata
        {
            DurationSeconds = 10,
            FilePath = "/test/video.mp4"
        };

        var highlights = await _detector.DetectHighlightsAsync(metadata);

        Assert.Single(highlights);
        Assert.Equal(0, highlights[0].StartSeconds);
        Assert.Equal(10, highlights[0].EndSeconds);
    }

    [Fact]
    public async Task DetectHighlightsAsync_MediumVideo_ReturnsMultipleSegments()
    {
        var metadata = new VideoMetadata
        {
            DurationSeconds = 45,
            FilePath = "/test/video.mp4"
        };

        var highlights = await _detector.DetectHighlightsAsync(metadata);

        Assert.True(highlights.Count >= 3);
        Assert.Contains(highlights, h => h.Reason.Contains("hook", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task DetectHighlightsAsync_LongVideo_ReturnsMultipleCandidates()
    {
        var metadata = new VideoMetadata
        {
            DurationSeconds = 300,
            FilePath = "/test/video.mp4"
        };

        var highlights = await _detector.DetectHighlightsAsync(metadata);

        Assert.True(highlights.Count >= 2);
        Assert.True(highlights[0].Score >= highlights[^1].Score); // Sorted by score desc
    }

    [Fact]
    public async Task DetectHighlightsAsync_ZeroDuration_ReturnsEmpty()
    {
        var metadata = new VideoMetadata
        {
            DurationSeconds = 0,
            FilePath = "/test/video.mp4"
        };

        var highlights = await _detector.DetectHighlightsAsync(metadata);

        Assert.Empty(highlights);
    }
}

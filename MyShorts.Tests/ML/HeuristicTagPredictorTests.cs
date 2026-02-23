using MyShorts.ML.Models;
using MyShorts.ML.Services;

namespace MyShorts.Tests.ML;

public class HeuristicTagPredictorTests
{
    private readonly HeuristicTagPredictor _predictor = new();

    [Fact]
    public async Task PredictTagsAsync_ComedyTitle_ReturnsComedyTag()
    {
        var metadata = CreateMetadata("Funny cat meme compilation", "funny,comedy");

        var tags = await _predictor.PredictTagsAsync(metadata);

        Assert.Contains(tags, t => t.Category == "comedy");
    }

    [Fact]
    public async Task PredictTagsAsync_GamingTitle_ReturnsGamingTag()
    {
        var metadata = CreateMetadata("Epic Fortnite gameplay highlights", "gaming");

        var tags = await _predictor.PredictTagsAsync(metadata);

        Assert.Contains(tags, t => t.Category == "gaming");
    }

    [Fact]
    public async Task PredictTagsAsync_ShortDuration_ReturnsFormatTag()
    {
        var metadata = CreateMetadata("Quick clip", "", duration: 12);

        var tags = await _predictor.PredictTagsAsync(metadata);

        Assert.Contains(tags, t => t.Tag == "ultra-short" && t.Category == "format");
    }

    [Fact]
    public async Task PredictTagsAsync_VerticalVideo_ReturnsVerticalTag()
    {
        var metadata = CreateMetadata("My video", "", width: 1080, height: 1920);

        var tags = await _predictor.PredictTagsAsync(metadata);

        Assert.Contains(tags, t => t.Tag == "vertical-video");
    }

    [Fact]
    public async Task PredictTagsAsync_4KVideo_Returns4KTag()
    {
        var metadata = CreateMetadata("My video", "", width: 3840, height: 2160);

        var tags = await _predictor.PredictTagsAsync(metadata);

        Assert.Contains(tags, t => t.Tag == "4k");
    }

    [Fact]
    public async Task PredictTagsAsync_NoMatchingKeywords_ReturnsGeneralTag()
    {
        var metadata = CreateMetadata("xyz123", "", width: 0, height: 0, duration: -1);

        var tags = await _predictor.PredictTagsAsync(metadata);

        Assert.Contains(tags, t => t.Tag == "general");
    }

    [Fact]
    public async Task PredictTagsAsync_MultipleCategories_ReturnsSorted()
    {
        var metadata = CreateMetadata("Funny cooking recipe tutorial", "food,comedy,education");

        var tags = await _predictor.PredictTagsAsync(metadata);

        Assert.True(tags.Count >= 3);
        // Should be sorted by confidence descending
        for (int i = 1; i < tags.Count; i++)
            Assert.True(tags[i - 1].Confidence >= tags[i].Confidence);
    }

    private static VideoMetadata CreateMetadata(
        string title, string tags,
        double duration = 25, int width = 1080, int height = 1920)
    {
        return new VideoMetadata
        {
            VideoId = Guid.NewGuid(),
            FilePath = "/test/video.mp4",
            OriginalFileName = $"{title.Replace(" ", "_")}.mp4",
            Title = title,
            Tags = tags,
            DurationSeconds = duration,
            Width = width,
            Height = height,
            FileSizeBytes = 5_000_000
        };
    }
}


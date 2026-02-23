using MyShorts.ML.Models;
using MyShorts.ML.Services;

namespace MyShorts.Tests.ML;

public class HeuristicViralityScorerTests
{
    private readonly HeuristicViralityScorer _scorer = new();

    [Fact]
    public async Task ScoreAsync_OptimalShortVideo_HighScore()
    {
        var metadata = CreateMetadata(duration: 15, height: 1920, width: 1080);
        var tags = new List<TagPrediction>
        {
            new() { Tag = "funny", Category = "comedy", Confidence = 0.9f },
            new() { Tag = "vertical-video", Category = "format", Confidence = 0.95f }
        };

        var score = await _scorer.ScoreAsync(metadata, tags);

        Assert.True(score > 0.7f, $"Expected > 0.7 but got {score}");
    }

    [Fact]
    public async Task ScoreAsync_LongHorizontalVideo_LowerScore()
    {
        var metadata = CreateMetadata(duration: 120, height: 720, width: 1280);
        var tags = new List<TagPrediction>
        {
            new() { Tag = "horizontal-video", Category = "format", Confidence = 0.9f }
        };

        var score = await _scorer.ScoreAsync(metadata, tags);

        Assert.True(score < 0.7f, $"Expected < 0.7 but got {score}");
    }

    [Fact]
    public async Task ScoreAsync_AlwaysBetween0And1()
    {
        var metadata = CreateMetadata(duration: 15, height: 2160, width: 1080);
        var tags = Enumerable.Range(0, 20).Select(i => new TagPrediction
        {
            Tag = $"tag{i}", Category = "comedy", Confidence = 1.0f
        }).ToList();
        tags.Add(new TagPrediction { Tag = "vertical-video", Category = "format", Confidence = 1.0f });

        var score = await _scorer.ScoreAsync(metadata, tags);

        Assert.InRange(score, 0f, 1f);
    }

    [Fact]
    public async Task ScoreAsync_EmptyTags_ReturnsBaseScore()
    {
        var metadata = CreateMetadata(duration: 30);
        var tags = new List<TagPrediction>();

        var score = await _scorer.ScoreAsync(metadata, tags);

        Assert.InRange(score, 0.4f, 0.75f);
    }

    [Fact]
    public async Task ScoreAsync_TitleWithQuestion_GetsBonus()
    {
        var metadataQ = CreateMetadata(title: "Can you believe this?");
        var metadataPlain = CreateMetadata(title: "Regular video");
        var tags = new List<TagPrediction>();

        var scoreQ = await _scorer.ScoreAsync(metadataQ, tags);
        var scorePlain = await _scorer.ScoreAsync(metadataPlain, tags);

        Assert.True(scoreQ > scorePlain);
    }

    private static VideoMetadata CreateMetadata(
        double duration = 25, int height = 1920, int width = 1080,
        string title = "Test Video")
    {
        return new VideoMetadata
        {
            VideoId = Guid.NewGuid(),
            FilePath = "/test/video.mp4",
            OriginalFileName = "test.mp4",
            Title = title,
            Tags = string.Empty,
            DurationSeconds = duration,
            Width = width,
            Height = height,
            FileSizeBytes = 5_000_000
        };
    }
}


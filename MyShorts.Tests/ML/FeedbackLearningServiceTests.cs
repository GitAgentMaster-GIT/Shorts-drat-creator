using MyShorts.Data.Entities;
using MyShorts.Data.Repositories;
using MyShorts.ML.Services;
using MyShorts.Tests.Helpers;

namespace MyShorts.Tests.ML;

public class FeedbackLearningServiceTests
{
    [Fact]
    public async Task EvaluateCurrentModelsAsync_NoFeedback_ReturnsNotReady()
    {
        using var db = TestDbFactory.CreateInMemory();
        var service = CreateService(db);

        var eval = await service.EvaluateCurrentModelsAsync();

        Assert.False(eval.ReadyForRetraining);
        Assert.Equal(0, eval.TotalFeedbackSamples);
        Assert.Contains("50", eval.RecommendedAction);
    }

    [Fact]
    public async Task EvaluateCurrentModelsAsync_WithFeedback_TracksProgress()
    {
        using var db = TestDbFactory.CreateInMemory();
        var videoRepo = new VideoRepository(db);
        var feedbackRepo = new FeedbackRepository(db);

        var video = TestDbFactory.CreateTestVideo();
        await videoRepo.CreateAsync(video);

        for (int i = 0; i < 30; i++)
        {
            await feedbackRepo.CreateAsync(new Feedback
            {
                VideoId = video.Id,
                Type = FeedbackType.TagAccuracy,
                Accepted = i % 3 != 0,
                UserRating = 3.5f + (i % 3) * 0.5f
            });
        }

        var service = CreateService(db);
        var eval = await service.EvaluateCurrentModelsAsync();

        Assert.Equal(30, eval.TotalFeedbackSamples);
        Assert.False(eval.ReadyForRetraining); // Need 50+
    }

    [Fact]
    public async Task CollectTrainingDataAsync_WithFeedback_ReturnsDataset()
    {
        using var db = TestDbFactory.CreateInMemory();
        var videoRepo = new VideoRepository(db);
        var feedbackRepo = new FeedbackRepository(db);
        var labelRepo = new LabelRepository(db);

        var video = TestDbFactory.CreateTestVideo();
        await videoRepo.CreateAsync(video);

        await labelRepo.CreateBatchAsync(new[]
        {
            new Label { VideoId = video.Id, Name = "funny", Category = "comedy", Confidence = 0.9f, Source = LabelSource.AutoML },
            new Label { VideoId = video.Id, Name = "correct-tag", Category = "user", Confidence = 1.0f, Source = LabelSource.Corrected }
        });

        await feedbackRepo.CreateAsync(new Feedback
        {
            VideoId = video.Id,
            Type = FeedbackType.TagAccuracy,
            Accepted = false,
            UserRating = 2.0f
        });

        var service = CreateService(db);
        var dataset = await service.CollectTrainingDataAsync();

        Assert.True(dataset.TotalSamples > 0);
        Assert.NotEmpty(dataset.TagSamples);
    }

    [Fact]
    public async Task RegisterRetrainedModelAsync_CreatesInactiveModel()
    {
        using var db = TestDbFactory.CreateInMemory();
        var service = CreateService(db);

        var model = await service.RegisterRetrainedModelAsync(
            "TestModel", "2.0.0", ModelType.TagClassifier,
            "/models/test.onnx", 0.92f, 0.88f, 1000, 50);

        Assert.NotEqual(Guid.Empty, model.Id);
        Assert.False(model.IsActive);
        Assert.Equal(0.92f, model.Accuracy);
    }

    private static FeedbackLearningService CreateService(MyShorts.Data.ShortsDbContext db)
    {
        return new FeedbackLearningService(
            new FeedbackRepository(db),
            new LabelRepository(db),
            new ModelVersionRepository(db));
    }
}


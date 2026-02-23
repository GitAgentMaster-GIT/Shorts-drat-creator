using MyShorts.Data;
using MyShorts.Data.Entities;
using MyShorts.Data.Repositories;

namespace MyShorts.ML.Services;

public class FeedbackLearningService
{
    private readonly FeedbackRepository _feedbackRepo;
    private readonly LabelRepository _labelRepo;
    private readonly ModelVersionRepository _modelRepo;

    public FeedbackLearningService(
        FeedbackRepository feedbackRepo,
        LabelRepository labelRepo,
        ModelVersionRepository modelRepo)
    {
        _feedbackRepo = feedbackRepo;
        _labelRepo = labelRepo;
        _modelRepo = modelRepo;
    }

    /// <summary>
    /// Collects all feedback data to prepare for model retraining.
    /// Returns training data as (features, labels) pairs for downstream training.
    /// </summary>
    public async Task<TrainingDataset> CollectTrainingDataAsync(CancellationToken ct = default)
    {
        var dataset = new TrainingDataset();

        var allFeedback = await _feedbackRepo.GetRecentFeedbackAsync(10000, ct);

        foreach (var fb in allFeedback.Where(f => f.Type == FeedbackType.TagAccuracy))
        {
            var labels = await _labelRepo.GetByVideoAsync(fb.VideoId, ct);
            dataset.TagSamples.Add(new TagTrainingSample
            {
                VideoId = fb.VideoId,
                PredictedLabels = labels.Where(l => l.Source == LabelSource.AutoML).Select(l => l.Name).ToList(),
                CorrectedLabels = labels.Where(l => l.Source == LabelSource.Corrected).Select(l => l.Name).ToList(),
                WasAccepted = fb.Accepted,
                UserRating = fb.UserRating
            });
        }

        foreach (var fb in allFeedback.Where(f => f.Type == FeedbackType.ViralityPrediction))
        {
            dataset.ViralitySamples.Add(new ViralityTrainingSample
            {
                VideoId = fb.VideoId,
                WasAccepted = fb.Accepted,
                UserRating = fb.UserRating
            });
        }

        foreach (var fb in allFeedback.Where(f => f.Type == FeedbackType.HighlightQuality))
        {
            dataset.HighlightSamples.Add(new HighlightTrainingSample
            {
                VideoId = fb.VideoId,
                WasAccepted = fb.Accepted,
                UserRating = fb.UserRating,
                Comment = fb.Comment
            });
        }

        return dataset;
    }

    /// <summary>
    /// Evaluates current model accuracy based on accumulated feedback.
    /// </summary>
    public async Task<ModelEvaluation> EvaluateCurrentModelsAsync(CancellationToken ct = default)
    {
        var eval = new ModelEvaluation();

        var totalFeedback = await _feedbackRepo.GetTotalFeedbackCountAsync(ct);
        eval.TotalFeedbackSamples = totalFeedback;

        eval.TagAccuracyRating = (float)await _feedbackRepo.GetAverageRatingAsync(FeedbackType.TagAccuracy, ct);
        eval.ViralityAccuracyRating = (float)await _feedbackRepo.GetAverageRatingAsync(FeedbackType.ViralityPrediction, ct);
        eval.HighlightQualityRating = (float)await _feedbackRepo.GetAverageRatingAsync(FeedbackType.HighlightQuality, ct);
        eval.OverallRating = (float)await _feedbackRepo.GetAverageRatingAsync(FeedbackType.OverallQuality, ct);

        eval.ReadyForRetraining = totalFeedback >= 50;
        eval.RecommendedAction = totalFeedback switch
        {
            < 10 => "Continue collecting feedback. Need at least 50 samples for meaningful retraining.",
            < 50 => $"Collected {totalFeedback}/50 minimum samples. Keep providing feedback on AI predictions.",
            < 200 => "Sufficient data for initial retraining. Consider exporting training data for model fine-tuning.",
            _ => "Large feedback dataset available. Recommended: run full retraining pipeline for significant accuracy gains."
        };

        return eval;
    }

    /// <summary>
    /// Registers a new model version after retraining.
    /// </summary>
    public async Task<ModelVersion> RegisterRetrainedModelAsync(
        string name, string version, ModelType type,
        string? onnxPath, float? accuracy, float? f1,
        int trainingSamples, int feedbackSamples,
        CancellationToken ct = default)
    {
        var model = new ModelVersion
        {
            Name = name,
            Version = version,
            Type = type,
            OnnxModelPath = onnxPath,
            Accuracy = accuracy,
            F1Score = f1,
            TrainingSamples = trainingSamples,
            FeedbackSamplesUsed = feedbackSamples,
            IsActive = false,
            Notes = $"Retrained with {feedbackSamples} feedback samples."
        };

        await _modelRepo.CreateAsync(model, ct);
        return model;
    }

    /// <summary>
    /// Activates a specific model version (deactivates others of same type).
    /// </summary>
    public async Task ActivateModelAsync(Guid modelId, CancellationToken ct = default)
    {
        await _modelRepo.SetActiveVersionAsync(modelId, ct);
    }
}

public class TrainingDataset
{
    public List<TagTrainingSample> TagSamples { get; set; } = new();
    public List<ViralityTrainingSample> ViralitySamples { get; set; } = new();
    public List<HighlightTrainingSample> HighlightSamples { get; set; } = new();
    public int TotalSamples => TagSamples.Count + ViralitySamples.Count + HighlightSamples.Count;
}

public class TagTrainingSample
{
    public Guid VideoId { get; set; }
    public List<string> PredictedLabels { get; set; } = new();
    public List<string> CorrectedLabels { get; set; } = new();
    public bool WasAccepted { get; set; }
    public float? UserRating { get; set; }
}

public class ViralityTrainingSample
{
    public Guid VideoId { get; set; }
    public bool WasAccepted { get; set; }
    public float? UserRating { get; set; }
}

public class HighlightTrainingSample
{
    public Guid VideoId { get; set; }
    public bool WasAccepted { get; set; }
    public float? UserRating { get; set; }
    public string? Comment { get; set; }
}

public class ModelEvaluation
{
    public int TotalFeedbackSamples { get; set; }
    public float TagAccuracyRating { get; set; }
    public float ViralityAccuracyRating { get; set; }
    public float HighlightQualityRating { get; set; }
    public float OverallRating { get; set; }
    public bool ReadyForRetraining { get; set; }
    public string RecommendedAction { get; set; } = string.Empty;
}

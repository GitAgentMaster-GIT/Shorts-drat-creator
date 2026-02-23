using Microsoft.AspNetCore.Mvc;
using MyShorts.API.DTOs;
using MyShorts.Data.Entities;
using MyShorts.Data.Repositories;
using MyShorts.ML.Services;

namespace MyShorts.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DashboardController : ControllerBase
{
    private readonly VideoRepository _videoRepo;
    private readonly FeedbackRepository _feedbackRepo;
    private readonly LabelRepository _labelRepo;
    private readonly ModelVersionRepository _modelRepo;
    private readonly FeedbackLearningService _learningService;

    public DashboardController(
        VideoRepository videoRepo,
        FeedbackRepository feedbackRepo,
        LabelRepository labelRepo,
        ModelVersionRepository modelRepo,
        FeedbackLearningService learningService)
    {
        _videoRepo = videoRepo;
        _feedbackRepo = feedbackRepo;
        _labelRepo = labelRepo;
        _modelRepo = modelRepo;
        _learningService = learningService;
    }

    /// <summary>
    /// Get full system dashboard with stats, model evaluation, and tag distribution.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<DashboardResponse>> GetDashboard(CancellationToken ct)
    {
        var statusCounts = await _videoRepo.GetStatusCountsAsync(ct);
        var totalVideos = await _videoRepo.GetTotalCountAsync(ct);
        var totalFeedback = await _feedbackRepo.GetTotalFeedbackCountAsync(ct);
        var modelEval = await _learningService.EvaluateCurrentModelsAsync(ct);
        var topTags = await _labelRepo.GetTagDistributionAsync(ct);

        return Ok(new DashboardResponse
        {
            TotalVideos = totalVideos,
            StatusCounts = statusCounts.ToDictionary(kv => kv.Key.ToString(), kv => kv.Value),
            TotalFeedback = totalFeedback,
            ModelEvaluation = new ModelEvaluationDto
            {
                TotalFeedbackSamples = modelEval.TotalFeedbackSamples,
                TagAccuracyRating = modelEval.TagAccuracyRating,
                ViralityAccuracyRating = modelEval.ViralityAccuracyRating,
                HighlightQualityRating = modelEval.HighlightQualityRating,
                OverallRating = modelEval.OverallRating,
                ReadyForRetraining = modelEval.ReadyForRetraining,
                RecommendedAction = modelEval.RecommendedAction
            },
            TopTags = topTags
        });
    }

    /// <summary>
    /// Get all registered model versions and their metrics.
    /// </summary>
    [HttpGet("models")]
    public async Task<ActionResult<List<ModelVersionDto>>> GetModels(CancellationToken ct)
    {
        var models = await _modelRepo.GetAllAsync(ct);
        return Ok(models.Select(m => new ModelVersionDto
        {
            Id = m.Id,
            Name = m.Name,
            Version = m.Version,
            Type = m.Type.ToString(),
            Accuracy = m.Accuracy,
            F1Score = m.F1Score,
            TrainingSamples = m.TrainingSamples,
            FeedbackSamplesUsed = m.FeedbackSamplesUsed,
            IsActive = m.IsActive,
            TrainedAtUtc = m.TrainedAtUtc
        }).ToList());
    }

    /// <summary>
    /// Activate a specific model version for inference.
    /// </summary>
    [HttpPost("models/{modelId:guid}/activate")]
    public async Task<IActionResult> ActivateModel(Guid modelId, CancellationToken ct)
    {
        await _learningService.ActivateModelAsync(modelId, ct);
        return Ok(new { message = $"Model {modelId} activated." });
    }

    /// <summary>
    /// Export training dataset for external model training.
    /// </summary>
    [HttpGet("training-data")]
    public async Task<ActionResult<object>> GetTrainingData(CancellationToken ct)
    {
        var dataset = await _learningService.CollectTrainingDataAsync(ct);
        return Ok(new
        {
            totalSamples = dataset.TotalSamples,
            tagSamples = dataset.TagSamples.Count,
            viralitySamples = dataset.ViralitySamples.Count,
            highlightSamples = dataset.HighlightSamples.Count,
            data = dataset
        });
    }
}

using Microsoft.AspNetCore.Mvc;
using MyShorts.API.DTOs;
using MyShorts.Data.Entities;
using MyShorts.Data.Repositories;
using MyShorts.ML.Interfaces;
using MyShorts.ML.Models;

namespace MyShorts.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AnalysisController : ControllerBase
{
    private readonly VideoRepository _videoRepo;
    private readonly LabelRepository _labelRepo;
    private readonly IVideoAnalyzer _analyzer;
    private readonly ILogger<AnalysisController> _logger;

    public AnalysisController(
        VideoRepository videoRepo,
        LabelRepository labelRepo,
        IVideoAnalyzer analyzer,
        ILogger<AnalysisController> logger)
    {
        _videoRepo = videoRepo;
        _labelRepo = labelRepo;
        _analyzer = analyzer;
        _logger = logger;
    }

    /// <summary>
    /// Run AI analysis on an already-uploaded video and return results immediately.
    /// </summary>
    [HttpPost("{videoId:guid}")]
    public async Task<ActionResult<AnalysisResultDto>> Analyze(Guid videoId, CancellationToken ct)
    {
        var video = await _videoRepo.GetByIdAsync(videoId, ct);
        if (video == null)
            return NotFound(new { error = $"Video {videoId} not found." });

        var metadata = new VideoMetadata
        {
            VideoId = video.Id,
            FilePath = video.StoragePath,
            OriginalFileName = video.OriginalFileName,
            DurationSeconds = video.DurationSeconds,
            Width = video.Width,
            Height = video.Height,
            FileSizeBytes = video.FileSizeBytes,
            Title = video.Title,
            Tags = video.Tags
        };

        var result = await _analyzer.AnalyzeAsync(metadata, ct);

        _logger.LogInformation(
            "On-demand analysis for {VideoId}: {TagCount} tags, virality={Virality:F2}, engagement={Engagement:F2} in {Time:F1}ms",
            videoId, result.Tags.Count, result.ViralityScore, result.EngagementScore, result.InferenceTimeMs);

        return Ok(new AnalysisResultDto
        {
            Tags = result.Tags.Select(t => new LabelDto
            {
                Name = t.Tag,
                Category = t.Category,
                Confidence = t.Confidence,
                Source = "AutoML"
            }).ToList(),
            ViralityScore = result.ViralityScore,
            EngagementScore = result.EngagementScore,
            SuggestedHighlights = result.SuggestedHighlights.Select(h => new HighlightDto
            {
                StartSeconds = h.StartSeconds,
                EndSeconds = h.EndSeconds,
                Score = h.Score,
                Reason = h.Reason
            }).ToList(),
            Safety = new SafetyDto
            {
                IsSafe = result.Safety.IsSafe,
                SafetyScore = result.Safety.SafetyScore,
                Flags = result.Safety.Flags
            },
            ModelVersion = result.ModelVersionUsed,
            InferenceTimeMs = result.InferenceTimeMs
        });
    }

    /// <summary>
    /// Get existing analysis labels for a video.
    /// </summary>
    [HttpGet("{videoId:guid}/labels")]
    public async Task<ActionResult<List<LabelDto>>> GetLabels(Guid videoId, CancellationToken ct)
    {
        var labels = await _labelRepo.GetByVideoAsync(videoId, ct);
        return Ok(labels.Select(l => new LabelDto
        {
            Id = l.Id,
            Name = l.Name,
            Category = l.Category,
            Confidence = l.Confidence,
            Source = l.Source.ToString()
        }).ToList());
    }

    /// <summary>
    /// Preview analysis without saving — test how the AI would score a hypothetical video.
    /// </summary>
    [HttpPost("preview")]
    public async Task<ActionResult<AnalysisResultDto>> PreviewAnalysis(
        [FromBody] PreviewAnalysisRequest request,
        CancellationToken ct)
    {
        var metadata = new VideoMetadata
        {
            VideoId = Guid.Empty,
            FilePath = string.Empty,
            OriginalFileName = request.FileName ?? "preview.mp4",
            DurationSeconds = request.DurationSeconds,
            Width = request.Width,
            Height = request.Height,
            FileSizeBytes = request.FileSizeBytes,
            Title = request.Title,
            Tags = request.Tags
        };

        var result = await _analyzer.AnalyzeAsync(metadata, ct);

        return Ok(new AnalysisResultDto
        {
            Tags = result.Tags.Select(t => new LabelDto
            {
                Name = t.Tag,
                Category = t.Category,
                Confidence = t.Confidence,
                Source = "Preview"
            }).ToList(),
            ViralityScore = result.ViralityScore,
            EngagementScore = result.EngagementScore,
            SuggestedHighlights = result.SuggestedHighlights.Select(h => new HighlightDto
            {
                StartSeconds = h.StartSeconds,
                EndSeconds = h.EndSeconds,
                Score = h.Score,
                Reason = h.Reason
            }).ToList(),
            Safety = new SafetyDto
            {
                IsSafe = result.Safety.IsSafe,
                SafetyScore = result.Safety.SafetyScore,
                Flags = result.Safety.Flags
            },
            ModelVersion = result.ModelVersionUsed,
            InferenceTimeMs = result.InferenceTimeMs
        });
    }
}

public class PreviewAnalysisRequest
{
    public string? Title { get; set; }
    public string? Tags { get; set; }
    public string? FileName { get; set; }
    public double DurationSeconds { get; set; }
    public int Width { get; set; } = 1080;
    public int Height { get; set; } = 1920;
    public long FileSizeBytes { get; set; }
}

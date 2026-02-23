using Microsoft.AspNetCore.Mvc;
using MyShorts.API.DTOs;
using MyShorts.Data.Entities;
using MyShorts.Data.Repositories;

namespace MyShorts.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FeedbackController : ControllerBase
{
    private readonly FeedbackRepository _feedbackRepo;
    private readonly LabelRepository _labelRepo;
    private readonly VideoRepository _videoRepo;
    private readonly ILogger<FeedbackController> _logger;

    public FeedbackController(
        FeedbackRepository feedbackRepo,
        LabelRepository labelRepo,
        VideoRepository videoRepo,
        ILogger<FeedbackController> logger)
    {
        _feedbackRepo = feedbackRepo;
        _labelRepo = labelRepo;
        _videoRepo = videoRepo;
        _logger = logger;
    }

    /// <summary>
    /// Submit feedback on AI-generated analysis. This data trains the AI to improve over time.
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<FeedbackDto>> SubmitFeedback(
        [FromBody] SubmitFeedbackRequest request,
        CancellationToken ct)
    {
        var video = await _videoRepo.GetByIdAsync(request.VideoId, ct);
        if (video == null)
            return NotFound(new { error = $"Video {request.VideoId} not found." });

        if (!Enum.TryParse<FeedbackType>(request.Type, true, out var feedbackType))
            return BadRequest(new { error = $"Invalid feedback type '{request.Type}'. Valid: {string.Join(", ", Enum.GetNames<FeedbackType>())}" });

        var feedback = new Feedback
        {
            VideoId = request.VideoId,
            Type = feedbackType,
            Accepted = request.Accepted,
            UserRating = request.UserRating,
            Comment = request.Comment
        };

        await _feedbackRepo.CreateAsync(feedback, ct);

        // If user provided corrected tags, store them as Corrected labels
        if (request.CorrectedTags != null && request.CorrectedTags.Count > 0)
        {
            var correctedLabels = request.CorrectedTags.Select(tag => new Label
            {
                VideoId = request.VideoId,
                Name = tag,
                Category = "user-corrected",
                Confidence = 1.0f,
                Source = LabelSource.Corrected
            }).ToList();

            await _labelRepo.CreateBatchAsync(correctedLabels, ct);
            _logger.LogInformation("Stored {Count} corrected labels for video {VideoId}.",
                correctedLabels.Count, request.VideoId);
        }

        _logger.LogInformation("Feedback {FeedbackId} submitted for video {VideoId}: {Type} — Accepted={Accepted}",
            feedback.Id, request.VideoId, feedbackType, request.Accepted);

        return Ok(new FeedbackDto
        {
            Id = feedback.Id,
            Type = feedback.Type.ToString(),
            Accepted = feedback.Accepted,
            UserRating = feedback.UserRating,
            Comment = feedback.Comment,
            CreatedAtUtc = feedback.CreatedAtUtc
        });
    }

    /// <summary>
    /// Get all feedback for a specific video.
    /// </summary>
    [HttpGet("video/{videoId:guid}")]
    public async Task<ActionResult<List<FeedbackDto>>> GetByVideo(Guid videoId, CancellationToken ct)
    {
        var feedbacks = await _feedbackRepo.GetByVideoAsync(videoId, ct);
        return Ok(feedbacks.Select(f => new FeedbackDto
        {
            Id = f.Id,
            Type = f.Type.ToString(),
            Accepted = f.Accepted,
            UserRating = f.UserRating,
            Comment = f.Comment,
            CreatedAtUtc = f.CreatedAtUtc
        }).ToList());
    }

    /// <summary>
    /// Get recent feedback across all videos.
    /// </summary>
    [HttpGet("recent")]
    public async Task<ActionResult<List<FeedbackDto>>> GetRecent(
        [FromQuery] int count = 100,
        CancellationToken ct = default)
    {
        var feedbacks = await _feedbackRepo.GetRecentFeedbackAsync(count, ct);
        return Ok(feedbacks.Select(f => new FeedbackDto
        {
            Id = f.Id,
            Type = f.Type.ToString(),
            Accepted = f.Accepted,
            UserRating = f.UserRating,
            Comment = f.Comment,
            CreatedAtUtc = f.CreatedAtUtc
        }).ToList());
    }
}

using Microsoft.AspNetCore.Mvc;
using MyShorts.API.DTOs;
using MyShorts.Data.Entities;
using MyShorts.Data.Repositories;

namespace MyShorts.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class VideosController : ControllerBase
{
    private readonly VideoRepository _videoRepo;
    private readonly JobRepository _jobRepo;
    private readonly IConfiguration _config;
    private readonly ILogger<VideosController> _logger;

    public VideosController(
        VideoRepository videoRepo,
        JobRepository jobRepo,
        IConfiguration config,
        ILogger<VideosController> logger)
    {
        _videoRepo = videoRepo;
        _jobRepo = jobRepo;
        _config = config;
        _logger = logger;
    }

    /// <summary>
    /// Upload a new video for AI analysis. Supports multipart form upload.
    /// </summary>
    [HttpPost("upload")]
    [RequestSizeLimit(500_000_000)] // 500 MB
    public async Task<ActionResult<VideoUploadResponse>> Upload(
        IFormFile file,
        [FromForm] string? title,
        [FromForm] string? description,
        [FromForm] string? tags,
        CancellationToken ct)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { error = "No file provided or file is empty." });

        var allowedExtensions = new[] { ".mp4", ".mov", ".avi", ".mkv", ".webm", ".m4v", ".flv", ".wmv" };
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!allowedExtensions.Contains(ext))
            return BadRequest(new { error = $"Unsupported file type '{ext}'. Allowed: {string.Join(", ", allowedExtensions)}" });

        var storagePath = _config["Storage:VideoPath"] ?? Path.Combine(Directory.GetCurrentDirectory(), "storage", "videos");
        Directory.CreateDirectory(storagePath);

        var videoId = Guid.NewGuid();
        var fileName = $"{videoId}{ext}";
        var fullPath = Path.Combine(storagePath, fileName);

        await using (var stream = new FileStream(fullPath, FileMode.Create))
        {
            await file.CopyToAsync(stream, ct);
        }

        var video = new Video
        {
            Id = videoId,
            Title = title ?? Path.GetFileNameWithoutExtension(file.FileName),
            Description = description,
            Tags = tags ?? string.Empty,
            OriginalFileName = file.FileName,
            StoragePath = fullPath,
            FileSizeBytes = file.Length,
            ContentType = file.ContentType,
            Status = VideoStatus.Queued
        };

        await _videoRepo.CreateAsync(video, ct);

        // Create the full processing pipeline job
        var job = new Job
        {
            VideoId = videoId,
            Type = JobType.FullPipeline,
            Status = JobStatus.Pending
        };
        await _jobRepo.CreateAsync(job, ct);

        _logger.LogInformation("Video {VideoId} uploaded: {FileName} ({Size} bytes). Job {JobId} queued.",
            videoId, file.FileName, file.Length, job.Id);

        return Ok(new VideoUploadResponse
        {
            VideoId = videoId,
            JobId = job.Id,
            Status = "Queued",
            Message = $"Video '{video.Title}' uploaded successfully. Processing job queued."
        });
    }

    /// <summary>
    /// Get video details including derivatives, labels, and job status.
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<VideoDetailResponse>> GetById(Guid id, CancellationToken ct)
    {
        var video = await _videoRepo.GetByIdAsync(id, ct);
        if (video == null)
            return NotFound(new { error = $"Video {id} not found." });

        return Ok(MapToDetail(video));
    }

    /// <summary>
    /// List all videos with pagination.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<VideoListResponse>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default)
    {
        var videos = await _videoRepo.GetAllAsync(page, pageSize, ct);
        var total = await _videoRepo.GetTotalCountAsync(ct);

        return Ok(new VideoListResponse
        {
            Videos = videos.Select(v => new VideoSummaryDto
            {
                Id = v.Id,
                Title = v.Title,
                Tags = v.Tags,
                Status = v.Status.ToString(),
                DurationSeconds = v.DurationSeconds,
                UploadedAtUtc = v.UploadedAtUtc,
                LabelCount = v.Labels.Count,
                DerivativeCount = v.Derivatives.Count
            }).ToList(),
            TotalCount = total,
            Page = page,
            PageSize = pageSize
        });
    }

    /// <summary>
    /// Delete a video and all associated data.
    /// </summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var video = await _videoRepo.GetByIdAsync(id, ct);
        if (video == null)
            return NotFound(new { error = $"Video {id} not found." });

        // Delete file from storage
        if (System.IO.File.Exists(video.StoragePath))
            System.IO.File.Delete(video.StoragePath);

        // Delete derivatives files
        foreach (var d in video.Derivatives)
        {
            if (System.IO.File.Exists(d.StoragePath))
                System.IO.File.Delete(d.StoragePath);
        }

        await _videoRepo.DeleteAsync(id, ct);
        _logger.LogInformation("Video {VideoId} deleted.", id);
        return NoContent();
    }

    /// <summary>
    /// Re-queue a video for reprocessing with the latest AI models.
    /// </summary>
    [HttpPost("{id:guid}/reprocess")]
    public async Task<ActionResult<VideoUploadResponse>> Reprocess(Guid id, CancellationToken ct)
    {
        var video = await _videoRepo.GetByIdAsync(id, ct);
        if (video == null)
            return NotFound(new { error = $"Video {id} not found." });

        video.Status = VideoStatus.Queued;
        await _videoRepo.UpdateAsync(video, ct);

        var job = new Job
        {
            VideoId = id,
            Type = JobType.FullPipeline,
            Status = JobStatus.Pending
        };
        await _jobRepo.CreateAsync(job, ct);

        return Ok(new VideoUploadResponse
        {
            VideoId = id,
            JobId = job.Id,
            Status = "Queued",
            Message = "Video reprocessing queued with latest models."
        });
    }

    private static VideoDetailResponse MapToDetail(Video v)
    {
        return new VideoDetailResponse
        {
            Id = v.Id,
            Title = v.Title,
            Description = v.Description,
            Tags = v.Tags,
            OriginalFileName = v.OriginalFileName,
            FileSizeBytes = v.FileSizeBytes,
            DurationSeconds = v.DurationSeconds,
            Width = v.Width,
            Height = v.Height,
            Status = v.Status.ToString(),
            UploadedAtUtc = v.UploadedAtUtc,
            Derivatives = v.Derivatives.Select(d => new DerivativeDto
            {
                Id = d.Id,
                Type = d.Type.ToString(),
                StoragePath = d.StoragePath,
                StartTimeSeconds = d.StartTimeSeconds,
                EndTimeSeconds = d.EndTimeSeconds
            }).ToList(),
            Labels = v.Labels.Select(l => new LabelDto
            {
                Id = l.Id,
                Name = l.Name,
                Category = l.Category,
                Confidence = l.Confidence,
                Source = l.Source.ToString()
            }).ToList(),
            Jobs = v.Jobs.Select(j => new JobDto
            {
                Id = j.Id,
                Type = j.Type.ToString(),
                Status = j.Status.ToString(),
                CreatedAtUtc = j.CreatedAtUtc,
                CompletedAtUtc = j.CompletedAtUtc,
                ErrorMessage = j.ErrorMessage
            }).ToList(),
            Feedbacks = v.Feedbacks.Select(f => new FeedbackDto
            {
                Id = f.Id,
                Type = f.Type.ToString(),
                Accepted = f.Accepted,
                UserRating = f.UserRating,
                Comment = f.Comment,
                CreatedAtUtc = f.CreatedAtUtc
            }).ToList()
        };
    }
}

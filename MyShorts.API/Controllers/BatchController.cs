using Microsoft.AspNetCore.Mvc;
using MyShorts.API.DTOs;
using MyShorts.Data.Entities;
using MyShorts.Data.Repositories;

namespace MyShorts.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BatchController : ControllerBase
{
    private readonly VideoRepository _videoRepo;
    private readonly JobRepository _jobRepo;
    private readonly IConfiguration _config;
    private readonly ILogger<BatchController> _logger;

    public BatchController(
        VideoRepository videoRepo,
        JobRepository jobRepo,
        IConfiguration config,
        ILogger<BatchController> logger)
    {
        _videoRepo = videoRepo;
        _jobRepo = jobRepo;
        _config = config;
        _logger = logger;
    }

    /// <summary>
    /// Upload multiple videos at once for batch AI processing.
    /// Send as multipart form with multiple 'files' fields.
    /// </summary>
    [HttpPost("upload")]
    [RequestSizeLimit(2_000_000_000)] // 2 GB total
    public async Task<ActionResult<BatchUploadResponse>> BatchUpload(
        [FromForm] List<IFormFile> files,
        [FromForm] string? tags,
        CancellationToken ct)
    {
        if (files == null || files.Count == 0)
            return BadRequest(new { error = "No files provided." });

        var allowedExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".mp4", ".mov", ".avi", ".mkv", ".webm", ".m4v", ".flv", ".wmv"
        };

        var storagePath = _config["Storage:VideoPath"]
            ?? Path.Combine(Directory.GetCurrentDirectory(), "storage", "videos");
        Directory.CreateDirectory(storagePath);

        var response = new BatchUploadResponse();

        foreach (var file in files)
        {
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(ext))
            {
                response.Skipped.Add(new BatchFileResult
                {
                    FileName = file.FileName,
                    Error = $"Unsupported file type '{ext}'."
                });
                continue;
            }

            if (file.Length == 0)
            {
                response.Skipped.Add(new BatchFileResult
                {
                    FileName = file.FileName,
                    Error = "File is empty."
                });
                continue;
            }

            try
            {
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
                    Title = Path.GetFileNameWithoutExtension(file.FileName),
                    Tags = tags ?? string.Empty,
                    OriginalFileName = file.FileName,
                    StoragePath = fullPath,
                    FileSizeBytes = file.Length,
                    ContentType = file.ContentType,
                    Status = VideoStatus.Queued
                };

                await _videoRepo.CreateAsync(video, ct);

                var job = new Job
                {
                    VideoId = videoId,
                    Type = JobType.FullPipeline,
                    Status = JobStatus.Pending
                };
                await _jobRepo.CreateAsync(job, ct);

                response.Uploaded.Add(new BatchFileResult
                {
                    FileName = file.FileName,
                    VideoId = videoId,
                    JobId = job.Id
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process batch file {FileName}", file.FileName);
                response.Skipped.Add(new BatchFileResult
                {
                    FileName = file.FileName,
                    Error = ex.Message
                });
            }
        }

        response.TotalReceived = files.Count;
        response.TotalUploaded = response.Uploaded.Count;
        response.TotalSkipped = response.Skipped.Count;

        _logger.LogInformation("Batch upload: {Uploaded}/{Total} files processed, {Skipped} skipped.",
            response.TotalUploaded, response.TotalReceived, response.TotalSkipped);

        return Ok(response);
    }

    /// <summary>
    /// Import videos from a local directory path (for bulk training data ingestion).
    /// </summary>
    [HttpPost("import-directory")]
    public async Task<ActionResult<BatchUploadResponse>> ImportFromDirectory(
        [FromBody] DirectoryImportRequest request,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.DirectoryPath) || !Directory.Exists(request.DirectoryPath))
            return BadRequest(new { error = $"Directory not found: {request.DirectoryPath}" });

        var allowedExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".mp4", ".mov", ".avi", ".mkv", ".webm", ".m4v", ".flv", ".wmv"
        };

        var videoFiles = Directory.GetFiles(request.DirectoryPath, "*.*", SearchOption.AllDirectories)
            .Where(f => allowedExtensions.Contains(Path.GetExtension(f)))
            .ToList();

        if (videoFiles.Count == 0)
            return BadRequest(new { error = "No video files found in the specified directory." });

        var storagePath = _config["Storage:VideoPath"]
            ?? Path.Combine(Directory.GetCurrentDirectory(), "storage", "videos");
        Directory.CreateDirectory(storagePath);

        var response = new BatchUploadResponse { TotalReceived = videoFiles.Count };

        foreach (var filePath in videoFiles)
        {
            try
            {
                var videoId = Guid.NewGuid();
                var ext = Path.GetExtension(filePath);
                var destPath = Path.Combine(storagePath, $"{videoId}{ext}");

                if (request.CopyFiles)
                    System.IO.File.Copy(filePath, destPath);
                else
                    destPath = filePath; // Reference in-place

                var fileInfo = new FileInfo(filePath);
                var video = new Video
                {
                    Id = videoId,
                    Title = Path.GetFileNameWithoutExtension(filePath),
                    Tags = request.Tags ?? string.Empty,
                    OriginalFileName = Path.GetFileName(filePath),
                    StoragePath = destPath,
                    FileSizeBytes = fileInfo.Length,
                    Status = VideoStatus.Queued
                };

                await _videoRepo.CreateAsync(video, ct);

                var job = new Job
                {
                    VideoId = videoId,
                    Type = JobType.FullPipeline,
                    Status = JobStatus.Pending
                };
                await _jobRepo.CreateAsync(job, ct);

                response.Uploaded.Add(new BatchFileResult
                {
                    FileName = Path.GetFileName(filePath),
                    VideoId = videoId,
                    JobId = job.Id
                });
            }
            catch (Exception ex)
            {
                response.Skipped.Add(new BatchFileResult
                {
                    FileName = Path.GetFileName(filePath),
                    Error = ex.Message
                });
            }
        }

        response.TotalUploaded = response.Uploaded.Count;
        response.TotalSkipped = response.Skipped.Count;

        _logger.LogInformation("Directory import from '{Dir}': {Uploaded}/{Total} files, {Skipped} skipped.",
            request.DirectoryPath, response.TotalUploaded, response.TotalReceived, response.TotalSkipped);

        return Ok(response);
    }
}

public class BatchUploadResponse
{
    public int TotalReceived { get; set; }
    public int TotalUploaded { get; set; }
    public int TotalSkipped { get; set; }
    public List<BatchFileResult> Uploaded { get; set; } = new();
    public List<BatchFileResult> Skipped { get; set; } = new();
}

public class BatchFileResult
{
    public string FileName { get; set; } = string.Empty;
    public Guid? VideoId { get; set; }
    public Guid? JobId { get; set; }
    public string? Error { get; set; }
}

public class DirectoryImportRequest
{
    public string DirectoryPath { get; set; } = string.Empty;
    public string? Tags { get; set; }
    public bool CopyFiles { get; set; } = true;
}

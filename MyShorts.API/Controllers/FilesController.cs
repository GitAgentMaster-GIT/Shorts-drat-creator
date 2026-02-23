using Microsoft.AspNetCore.Mvc;
using MyShorts.Data.Repositories;

namespace MyShorts.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FilesController : ControllerBase
{
    private readonly DerivativeRepository _derivativeRepo;
    private readonly VideoRepository _videoRepo;

    public FilesController(DerivativeRepository derivativeRepo, VideoRepository videoRepo)
    {
        _derivativeRepo = derivativeRepo;
        _videoRepo = videoRepo;
    }

    /// <summary>
    /// Serve a derivative file (thumbnail, keyframe, highlight clip, audio).
    /// </summary>
    [HttpGet("derivative/{id:guid}")]
    public async Task<IActionResult> GetDerivativeFile(Guid id, CancellationToken ct)
    {
        var derivative = await _derivativeRepo.GetByIdAsync(id, ct);
        if (derivative == null)
            return NotFound(new { error = "Derivative not found." });

        if (!System.IO.File.Exists(derivative.StoragePath))
            return NotFound(new { error = "File no longer exists on disk." });

        var contentType = derivative.ContentType ?? "application/octet-stream";
        var fileName = Path.GetFileName(derivative.StoragePath);
        return PhysicalFile(derivative.StoragePath, contentType, fileName);
    }

    /// <summary>
    /// Serve the original video file.
    /// </summary>
    [HttpGet("video/{id:guid}")]
    public async Task<IActionResult> GetVideoFile(Guid id, CancellationToken ct)
    {
        var video = await _videoRepo.GetByIdAsync(id, ct);
        if (video == null)
            return NotFound(new { error = "Video not found." });

        if (!System.IO.File.Exists(video.StoragePath))
            return NotFound(new { error = "Video file no longer exists on disk." });

        var contentType = video.ContentType ?? "video/mp4";
        return PhysicalFile(video.StoragePath, contentType, video.OriginalFileName, enableRangeProcessing: true);
    }
}

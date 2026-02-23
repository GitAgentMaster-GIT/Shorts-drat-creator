using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyShorts.Data;
using MyShorts.ML.Interfaces;

namespace MyShorts.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    private readonly ShortsDbContext _db;
    private readonly IOnnxModelRunner _onnxRunner;
    private readonly IConfiguration _config;

    public HealthController(ShortsDbContext db, IOnnxModelRunner onnxRunner, IConfiguration config)
    {
        _db = db;
        _onnxRunner = onnxRunner;
        _config = config;
    }

    /// <summary>
    /// Full system health check — database, storage, ML engine status.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<SystemHealthResponse>> GetHealth(CancellationToken ct)
    {
        var response = new SystemHealthResponse
        {
            Timestamp = DateTime.UtcNow,
            Version = typeof(HealthController).Assembly.GetName().Version?.ToString() ?? "1.0.0"
        };

        // Database check
        try
        {
            await _db.Database.CanConnectAsync(ct);
            response.Database = new ComponentHealth { Status = "Healthy", Message = "SQLite connected." };
            response.DatabaseVideoCount = await _db.Videos.CountAsync(ct);
            response.DatabaseJobCount = await _db.Jobs.CountAsync(ct);
            response.DatabaseFeedbackCount = await _db.Feedbacks.CountAsync(ct);
        }
        catch (Exception ex)
        {
            response.Database = new ComponentHealth { Status = "Unhealthy", Message = ex.Message };
        }

        // Storage check
        var storagePaths = new[]
        {
            _config["Storage:VideoPath"] ?? "./storage/videos",
            _config["Storage:ThumbnailPath"] ?? "./storage/thumbnails",
            _config["Storage:DerivativePath"] ?? "./storage/derivatives",
            _config["Storage:ModelPath"] ?? "./storage/models"
        };

        var allStorageOk = true;
        var storageMessages = new List<string>();
        foreach (var path in storagePaths)
        {
            if (Directory.Exists(path))
            {
                storageMessages.Add($"{Path.GetFileName(path)}: OK");
            }
            else
            {
                try
                {
                    Directory.CreateDirectory(path);
                    storageMessages.Add($"{Path.GetFileName(path)}: Created");
                }
                catch
                {
                    allStorageOk = false;
                    storageMessages.Add($"{Path.GetFileName(path)}: MISSING");
                }
            }
        }

        response.Storage = new ComponentHealth
        {
            Status = allStorageOk ? "Healthy" : "Degraded",
            Message = string.Join("; ", storageMessages)
        };

        // ML Engine check
        response.MLEngine = new ComponentHealth
        {
            Status = "Healthy",
            Message = _onnxRunner.IsModelLoaded
                ? "ONNX model loaded and ready."
                : "Running in heuristic mode (no ONNX model loaded). Upload .onnx model to upgrade."
        };

        // FFmpeg check
        try
        {
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "ffmpeg",
                Arguments = "-version",
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var process = System.Diagnostics.Process.Start(psi);
            if (process != null)
            {
                var output = await process.StandardOutput.ReadLineAsync(ct);
                await process.WaitForExitAsync(ct);
                response.FFmpeg = new ComponentHealth
                {
                    Status = "Healthy",
                    Message = output?.Trim() ?? "FFmpeg available"
                };
            }
        }
        catch
        {
            response.FFmpeg = new ComponentHealth
            {
                Status = "Degraded",
                Message = "FFmpeg not found on PATH. Video processing (thumbnails, clips) will be skipped. Install FFmpeg for full functionality."
            };
        }

        response.OverallStatus = (response.Database.Status == "Healthy" && response.Storage.Status == "Healthy")
            ? "Healthy"
            : "Degraded";

        return Ok(response);
    }
}

public class SystemHealthResponse
{
    public string OverallStatus { get; set; } = "Unknown";
    public DateTime Timestamp { get; set; }
    public string Version { get; set; } = string.Empty;
    public ComponentHealth Database { get; set; } = new();
    public ComponentHealth Storage { get; set; } = new();
    public ComponentHealth MLEngine { get; set; } = new();
    public ComponentHealth FFmpeg { get; set; } = new();
    public int DatabaseVideoCount { get; set; }
    public int DatabaseJobCount { get; set; }
    public int DatabaseFeedbackCount { get; set; }
}

public class ComponentHealth
{
    public string Status { get; set; } = "Unknown";
    public string Message { get; set; } = string.Empty;
}

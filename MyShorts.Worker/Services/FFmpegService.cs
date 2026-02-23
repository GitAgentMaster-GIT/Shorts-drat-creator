using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;

namespace MyShorts.Worker.Services;

public class FFmpegService
{
    private readonly ILogger<FFmpegService> _logger;
    private readonly IConfiguration _config;

    public FFmpegService(ILogger<FFmpegService> logger, IConfiguration config)
    {
        _logger = logger;
        _config = config;
    }

    /// <summary>
    /// Probe video to extract duration, resolution, etc.
    /// </summary>
    public async Task<VideoProbeResult> ProbeAsync(string filePath, CancellationToken ct = default)
    {
        var result = new VideoProbeResult();

        var args = $"-v error -select_streams v:0 -show_entries stream=width,height,duration,r_frame_rate -show_entries format=duration -of csv=p=0 \"{filePath}\"";
        var output = await RunProcessAsync("ffprobe", args, ct);

        _logger.LogDebug("ffprobe output for {File}: {Output}", filePath, output);

        var lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        foreach (var line in lines)
        {
            var parts = line.Trim().Split(',');
            if (parts.Length >= 3)
            {
                if (int.TryParse(parts[0], out var w)) result.Width = w;
                if (int.TryParse(parts[1], out var h)) result.Height = h;
                if (double.TryParse(parts[2], CultureInfo.InvariantCulture, out var dur) && dur > 0)
                    result.DurationSeconds = dur;
            }
            else if (parts.Length == 1 && double.TryParse(parts[0], CultureInfo.InvariantCulture, out var d) && d > 0)
            {
                result.DurationSeconds = d;
            }
        }

        // Fallback: parse duration from stderr with a separate call
        if (result.DurationSeconds <= 0)
        {
            var durationOutput = await RunProcessAsync("ffprobe", $"-v error -show_entries format=duration -of default=noprint_wrappers=1:nokey=1 \"{filePath}\"", ct);
            if (double.TryParse(durationOutput.Trim(), CultureInfo.InvariantCulture, out var fd))
                result.DurationSeconds = fd;
        }

        return result;
    }

    /// <summary>
    /// Extract thumbnails at regular intervals.
    /// </summary>
    public async Task<List<string>> ExtractThumbnailsAsync(string filePath, string outputDir, int count = 5, CancellationToken ct = default)
    {
        Directory.CreateDirectory(outputDir);
        var videoId = Path.GetFileNameWithoutExtension(filePath);
        var paths = new List<string>();

        // Use fps filter to extract evenly spaced thumbnails
        var fpsFilter = count <= 1 ? "fps=1/10" : $"fps=1/5";
        var outputPattern = Path.Combine(outputDir, $"{videoId}_thumb%03d.jpg");

        var args = $"-i \"{filePath}\" -vf \"{fpsFilter}\" -frames:v {count} -q:v 2 \"{outputPattern}\"";
        await RunProcessAsync("ffmpeg", args, ct);

        // Collect generated files
        for (int i = 1; i <= count; i++)
        {
            var thumbPath = Path.Combine(outputDir, $"{videoId}_thumb{i:D3}.jpg");
            if (File.Exists(thumbPath))
                paths.Add(thumbPath);
        }

        _logger.LogInformation("Extracted {Count} thumbnails for {VideoId}", paths.Count, videoId);
        return paths;
    }

    /// <summary>
    /// Extract keyframes (I-frames) from the video.
    /// </summary>
    public async Task<List<string>> ExtractKeyframesAsync(string filePath, string outputDir, int maxKeyframes = 10, CancellationToken ct = default)
    {
        Directory.CreateDirectory(outputDir);
        var videoId = Path.GetFileNameWithoutExtension(filePath);
        var outputPattern = Path.Combine(outputDir, $"{videoId}_key%03d.jpg");

        var args = $"-i \"{filePath}\" -vf \"select=eq(pict_type\\,I)\" -vsync vfr -frames:v {maxKeyframes} -q:v 2 \"{outputPattern}\"";
        await RunProcessAsync("ffmpeg", args, ct);

        var paths = new List<string>();
        for (int i = 1; i <= maxKeyframes; i++)
        {
            var keyPath = Path.Combine(outputDir, $"{videoId}_key{i:D3}.jpg");
            if (File.Exists(keyPath))
                paths.Add(keyPath);
        }

        _logger.LogInformation("Extracted {Count} keyframes for {VideoId}", paths.Count, videoId);
        return paths;
    }

    /// <summary>
    /// Extract a highlight clip from start to end time.
    /// </summary>
    public async Task<string> ExtractClipAsync(string filePath, string outputDir, double startSec, double endSec, CancellationToken ct = default)
    {
        Directory.CreateDirectory(outputDir);
        var videoId = Path.GetFileNameWithoutExtension(filePath);
        var duration = endSec - startSec;
        var outputPath = Path.Combine(outputDir, $"{videoId}_clip_{startSec:F0}_{endSec:F0}.mp4");

        var args = $"-i \"{filePath}\" -ss {startSec.ToString(CultureInfo.InvariantCulture)} -t {duration.ToString(CultureInfo.InvariantCulture)} -c copy -avoid_negative_ts make_zero \"{outputPath}\"";
        await RunProcessAsync("ffmpeg", args, ct);

        _logger.LogInformation("Extracted clip {Start}s-{End}s for {VideoId}", startSec, endSec, videoId);
        return outputPath;
    }

    /// <summary>
    /// Extract audio track from video.
    /// </summary>
    public async Task<string> ExtractAudioAsync(string filePath, string outputDir, CancellationToken ct = default)
    {
        Directory.CreateDirectory(outputDir);
        var videoId = Path.GetFileNameWithoutExtension(filePath);
        var outputPath = Path.Combine(outputDir, $"{videoId}_audio.wav");

        var args = $"-i \"{filePath}\" -vn -acodec pcm_s16le -ar 16000 -ac 1 \"{outputPath}\"";
        await RunProcessAsync("ffmpeg", args, ct);

        _logger.LogInformation("Extracted audio for {VideoId}", videoId);
        return outputPath;
    }

    private async Task<string> RunProcessAsync(string executable, string arguments, CancellationToken ct)
    {
        _logger.LogDebug("Running: {Exe} {Args}", executable, arguments);

        var psi = new ProcessStartInfo
        {
            FileName = executable,
            Arguments = arguments,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = new Process { StartInfo = psi };
        var stdout = string.Empty;
        var stderr = string.Empty;

        process.Start();

        var stdoutTask = process.StandardOutput.ReadToEndAsync(ct);
        var stderrTask = process.StandardError.ReadToEndAsync(ct);

        await process.WaitForExitAsync(ct);

        stdout = await stdoutTask;
        stderr = await stderrTask;

        if (process.ExitCode != 0)
        {
            _logger.LogWarning("{Exe} exited with code {Code}. stderr: {Err}", executable, process.ExitCode, stderr);
        }

        return string.IsNullOrWhiteSpace(stdout) ? stderr : stdout;
    }
}

public class VideoProbeResult
{
    public double DurationSeconds { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
}

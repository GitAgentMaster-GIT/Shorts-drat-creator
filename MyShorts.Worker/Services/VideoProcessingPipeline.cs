using MyShorts.Data.Entities;
using MyShorts.Data.Repositories;
using MyShorts.ML.Interfaces;
using MyShorts.ML.Models;

namespace MyShorts.Worker.Services;

public class VideoProcessingPipeline
{
    private readonly FFmpegService _ffmpeg;
    private readonly IVideoAnalyzer _analyzer;
    private readonly VideoRepository _videoRepo;
    private readonly JobRepository _jobRepo;
    private readonly DerivativeRepository _derivativeRepo;
    private readonly LabelRepository _labelRepo;
    private readonly IConfiguration _config;
    private readonly ILogger<VideoProcessingPipeline> _logger;

    public VideoProcessingPipeline(
        FFmpegService ffmpeg,
        IVideoAnalyzer analyzer,
        VideoRepository videoRepo,
        JobRepository jobRepo,
        DerivativeRepository derivativeRepo,
        LabelRepository labelRepo,
        IConfiguration config,
        ILogger<VideoProcessingPipeline> logger)
    {
        _ffmpeg = ffmpeg;
        _analyzer = analyzer;
        _videoRepo = videoRepo;
        _jobRepo = jobRepo;
        _derivativeRepo = derivativeRepo;
        _labelRepo = labelRepo;
        _config = config;
        _logger = logger;
    }

    public async Task ProcessJobAsync(Job job, CancellationToken ct)
    {
        var video = job.Video ?? await _videoRepo.GetByIdAsync(job.VideoId, ct);
        if (video == null)
        {
            await _jobRepo.MarkFailedAsync(job.Id, "Video record not found.", ct);
            return;
        }

        if (!File.Exists(video.StoragePath))
        {
            await _jobRepo.MarkFailedAsync(job.Id, $"Video file not found at: {video.StoragePath}", ct);
            return;
        }

        try
        {
            video.Status = VideoStatus.Processing;
            await _videoRepo.UpdateAsync(video, ct);

            _logger.LogInformation("Processing video {VideoId}: {Title}", video.Id, video.Title);

            // Step 1: Probe video metadata
            var probe = await ProbeVideoAsync(video, ct);

            // Step 2: Extract thumbnails
            var thumbnails = await ExtractThumbnailsAsync(video, ct);

            // Step 3: Extract keyframes
            var keyframes = await ExtractKeyframesAsync(video, ct);

            // Step 4: Extract audio (for future transcription)
            var audioPath = await ExtractAudioAsync(video, ct);

            // Step 5: Run AI analysis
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
                Tags = video.Tags,
                ThumbnailPaths = thumbnails,
                KeyframePaths = keyframes,
                AudioPath = audioPath
            };

            var analysisResult = await _analyzer.AnalyzeAsync(metadata, ct);

            // Step 6: Store AI labels
            await StoreLabelResultsAsync(video.Id, analysisResult, ct);

            // Step 7: Extract suggested highlight clips
            await ExtractHighlightClipsAsync(video, analysisResult, ct);

            // Step 8: Mark as complete
            video.Status = VideoStatus.Analyzed;
            await _videoRepo.UpdateAsync(video, ct);
            await _jobRepo.MarkCompletedAsync(job.Id, analysisResult.ModelVersionUsed, ct);

            _logger.LogInformation(
                "Video {VideoId} processed successfully. Tags: {TagCount}, Virality: {Virality:F2}, Engagement: {Engagement:F2}, Inference: {Time:F1}ms",
                video.Id, analysisResult.Tags.Count, analysisResult.ViralityScore,
                analysisResult.EngagementScore, analysisResult.InferenceTimeMs);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process video {VideoId}", video.Id);
            video.Status = VideoStatus.Failed;
            await _videoRepo.UpdateAsync(video, ct);
            await _jobRepo.MarkFailedAsync(job.Id, ex.Message, ct);
        }
    }

    private async Task<VideoProbeResult> ProbeVideoAsync(Video video, CancellationToken ct)
    {
        try
        {
            var probe = await _ffmpeg.ProbeAsync(video.StoragePath, ct);
            video.DurationSeconds = probe.DurationSeconds;
            video.Width = probe.Width;
            video.Height = probe.Height;
            await _videoRepo.UpdateAsync(video, ct);
            _logger.LogInformation("Probed video {VideoId}: {W}x{H}, {Dur:F1}s", video.Id, probe.Width, probe.Height, probe.DurationSeconds);
            return probe;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "FFprobe failed for {VideoId}. Continuing with defaults.", video.Id);
            return new VideoProbeResult();
        }
    }

    private async Task<List<string>> ExtractThumbnailsAsync(Video video, CancellationToken ct)
    {
        try
        {
            var thumbDir = _config["Storage:ThumbnailPath"]
                ?? Path.Combine(Directory.GetCurrentDirectory(), "storage", "thumbnails");
            var thumbs = await _ffmpeg.ExtractThumbnailsAsync(video.StoragePath, thumbDir, 5, ct);

            var derivatives = thumbs.Select((path, i) => new Derivative
            {
                VideoId = video.Id,
                Type = DerivativeType.Thumbnail,
                StoragePath = path,
                ContentType = "image/jpeg",
                FileSizeBytes = new FileInfo(path).Length,
                StartTimeSeconds = i * (video.DurationSeconds / Math.Max(thumbs.Count, 1))
            }).ToList();

            if (derivatives.Count > 0)
                await _derivativeRepo.CreateBatchAsync(derivatives, ct);

            return thumbs;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Thumbnail extraction failed for {VideoId}. FFmpeg may not be installed.", video.Id);
            return new List<string>();
        }
    }

    private async Task<List<string>> ExtractKeyframesAsync(Video video, CancellationToken ct)
    {
        try
        {
            var keyDir = _config["Storage:ThumbnailPath"]
                ?? Path.Combine(Directory.GetCurrentDirectory(), "storage", "thumbnails");
            var keys = await _ffmpeg.ExtractKeyframesAsync(video.StoragePath, keyDir, 10, ct);

            var derivatives = keys.Select(path => new Derivative
            {
                VideoId = video.Id,
                Type = DerivativeType.Keyframe,
                StoragePath = path,
                ContentType = "image/jpeg",
                FileSizeBytes = File.Exists(path) ? new FileInfo(path).Length : 0
            }).ToList();

            if (derivatives.Count > 0)
                await _derivativeRepo.CreateBatchAsync(derivatives, ct);

            return keys;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Keyframe extraction failed for {VideoId}.", video.Id);
            return new List<string>();
        }
    }

    private async Task<string?> ExtractAudioAsync(Video video, CancellationToken ct)
    {
        try
        {
            var derivDir = _config["Storage:DerivativePath"]
                ?? Path.Combine(Directory.GetCurrentDirectory(), "storage", "derivatives");
            var audioPath = await _ffmpeg.ExtractAudioAsync(video.StoragePath, derivDir, ct);

            if (File.Exists(audioPath))
            {
                await _derivativeRepo.CreateAsync(new Derivative
                {
                    VideoId = video.Id,
                    Type = DerivativeType.AudioTrack,
                    StoragePath = audioPath,
                    ContentType = "audio/wav",
                    FileSizeBytes = new FileInfo(audioPath).Length
                }, ct);
            }

            return audioPath;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Audio extraction failed for {VideoId}.", video.Id);
            return null;
        }
    }

    private async Task StoreLabelResultsAsync(Guid videoId, ML.Models.VideoAnalysisResult result, CancellationToken ct)
    {
        // Remove old auto labels before storing new ones
        await _labelRepo.DeleteByVideoAsync(videoId, LabelSource.AutoML, ct);

        var labels = result.Tags.Select(t => new Label
        {
            VideoId = videoId,
            Name = t.Tag,
            Category = t.Category,
            Confidence = t.Confidence,
            Source = LabelSource.AutoML,
            ModelVersion = result.ModelVersionUsed
        }).ToList();

        // Add virality and engagement as special labels
        labels.Add(new Label
        {
            VideoId = videoId,
            Name = $"virality-score:{result.ViralityScore:F3}",
            Category = "score",
            Confidence = result.ViralityScore,
            Source = LabelSource.AutoML,
            ModelVersion = result.ModelVersionUsed
        });

        labels.Add(new Label
        {
            VideoId = videoId,
            Name = $"engagement-score:{result.EngagementScore:F3}",
            Category = "score",
            Confidence = result.EngagementScore,
            Source = LabelSource.AutoML,
            ModelVersion = result.ModelVersionUsed
        });

        // Safety labels
        if (!result.Safety.IsSafe)
        {
            foreach (var flag in result.Safety.Flags)
            {
                labels.Add(new Label
                {
                    VideoId = videoId,
                    Name = flag,
                    Category = "safety",
                    Confidence = 1.0f - result.Safety.SafetyScore,
                    Source = LabelSource.AutoML,
                    ModelVersion = result.ModelVersionUsed
                });
            }
        }

        await _labelRepo.CreateBatchAsync(labels, ct);
    }

    private async Task ExtractHighlightClipsAsync(Video video, ML.Models.VideoAnalysisResult result, CancellationToken ct)
    {
        if (result.SuggestedHighlights.Count == 0 || video.DurationSeconds <= 0)
            return;

        try
        {
            var clipDir = _config["Storage:DerivativePath"]
                ?? Path.Combine(Directory.GetCurrentDirectory(), "storage", "derivatives");

            // Extract top 3 highlights
            var topHighlights = result.SuggestedHighlights.Take(3).ToList();
            foreach (var hl in topHighlights)
            {
                var clipPath = await _ffmpeg.ExtractClipAsync(
                    video.StoragePath, clipDir, hl.StartSeconds, hl.EndSeconds, ct);

                if (File.Exists(clipPath))
                {
                    await _derivativeRepo.CreateAsync(new Derivative
                    {
                        VideoId = video.Id,
                        Type = DerivativeType.Highlight,
                        StoragePath = clipPath,
                        ContentType = "video/mp4",
                        FileSizeBytes = new FileInfo(clipPath).Length,
                        StartTimeSeconds = hl.StartSeconds,
                        EndTimeSeconds = hl.EndSeconds
                    }, ct);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Highlight clip extraction failed for {VideoId}.", video.Id);
        }
    }
}

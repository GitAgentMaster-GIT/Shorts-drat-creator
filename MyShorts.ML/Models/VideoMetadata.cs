namespace MyShorts.ML.Models;

public class VideoMetadata
{
    public Guid VideoId { get; set; }
    public string FilePath { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public double DurationSeconds { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public long FileSizeBytes { get; set; }
    public string? Title { get; set; }
    public string? Tags { get; set; }
    public List<string> ThumbnailPaths { get; set; } = new();
    public List<string> KeyframePaths { get; set; } = new();
    public string? AudioPath { get; set; }
    public string? TranscriptPath { get; set; }
}

using MyShorts.ML.Interfaces;
using MyShorts.ML.Models;

namespace MyShorts.ML.Services;

public class HeuristicHighlightDetector : IHighlightDetector
{
    public Task<List<HighlightSegment>> DetectHighlightsAsync(VideoMetadata metadata, CancellationToken ct = default)
    {
        var highlights = new List<HighlightSegment>();
        var duration = metadata.DurationSeconds;

        if (duration <= 0)
            return Task.FromResult(highlights);

        if (duration <= 15)
        {
            highlights.Add(new HighlightSegment
            {
                StartSeconds = 0,
                EndSeconds = duration,
                Score = 0.85f,
                Reason = "Full clip is already short-form length"
            });
        }
        else if (duration <= 60)
        {
            // Hook segment (first 3 seconds)
            highlights.Add(new HighlightSegment
            {
                StartSeconds = 0,
                EndSeconds = Math.Min(3, duration),
                Score = 0.9f,
                Reason = "Opening hook — first impression"
            });

            // Mid-content peak
            var midStart = duration * 0.3;
            var midEnd = Math.Min(midStart + 10, duration);
            highlights.Add(new HighlightSegment
            {
                StartSeconds = midStart,
                EndSeconds = midEnd,
                Score = 0.75f,
                Reason = "Mid-content engagement peak"
            });

            // Climax / ending
            var endStart = Math.Max(0, duration - 5);
            highlights.Add(new HighlightSegment
            {
                StartSeconds = endStart,
                EndSeconds = duration,
                Score = 0.8f,
                Reason = "Ending/climax segment"
            });
        }
        else
        {
            // For longer videos, generate multiple 10-15s candidate segments
            var segmentLength = 12.0;
            var numSegments = Math.Min(5, (int)(duration / segmentLength));

            // Always include the hook
            highlights.Add(new HighlightSegment
            {
                StartSeconds = 0,
                EndSeconds = Math.Min(segmentLength, duration),
                Score = 0.88f,
                Reason = "Opening hook segment"
            });

            for (int i = 1; i < numSegments; i++)
            {
                var start = (duration / numSegments) * i;
                var end = Math.Min(start + segmentLength, duration);
                highlights.Add(new HighlightSegment
                {
                    StartSeconds = start,
                    EndSeconds = end,
                    Score = 0.7f - (i * 0.05f),
                    Reason = $"Candidate segment {i + 1} at {start:F1}s"
                });
            }
        }

        return Task.FromResult(highlights.OrderByDescending(h => h.Score).ToList());
    }
}

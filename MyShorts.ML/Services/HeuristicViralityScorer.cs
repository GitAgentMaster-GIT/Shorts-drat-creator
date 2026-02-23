using MyShorts.ML.Interfaces;
using MyShorts.ML.Models;

namespace MyShorts.ML.Services;

public class HeuristicViralityScorer : IViralityScorer
{
    public Task<float> ScoreAsync(VideoMetadata metadata, List<TagPrediction> tags, CancellationToken ct = default)
    {
        float score = 0.5f;

        // Optimal short-form duration (15-30s sweet spot)
        if (metadata.DurationSeconds >= 10 && metadata.DurationSeconds <= 15)
            score += 0.12f;
        else if (metadata.DurationSeconds > 15 && metadata.DurationSeconds <= 30)
            score += 0.10f;
        else if (metadata.DurationSeconds > 30 && metadata.DurationSeconds <= 60)
            score += 0.05f;
        else if (metadata.DurationSeconds > 60)
            score -= 0.05f;

        // Vertical format bonus (native short-form)
        var isVertical = tags.Any(t => t.Tag == "vertical-video");
        if (isVertical) score += 0.08f;

        // High quality bonus
        if (metadata.Height >= 1080) score += 0.06f;
        if (metadata.Height >= 2160) score += 0.04f;

        // Trending category bonuses
        var highViralCategories = new[] { "comedy", "music", "gaming", "pets", "asmr", "motivation" };
        var tagCategories = tags.Select(t => t.Category).Distinct().ToList();
        foreach (var cat in tagCategories)
        {
            if (highViralCategories.Contains(cat))
                score += 0.06f;
        }

        // Tag diversity bonus
        var uniqueCategories = tagCategories.Count;
        if (uniqueCategories >= 2) score += 0.04f;
        if (uniqueCategories >= 3) score += 0.02f;

        // Title quality bonus
        if (!string.IsNullOrWhiteSpace(metadata.Title))
        {
            if (metadata.Title.Length >= 5 && metadata.Title.Length <= 60)
                score += 0.04f;
            if (metadata.Title.Contains('?') || metadata.Title.Contains('!'))
                score += 0.02f;
        }

        // Has user tags
        if (!string.IsNullOrWhiteSpace(metadata.Tags))
            score += 0.03f;

        return Task.FromResult(Math.Clamp(score, 0f, 1f));
    }
}

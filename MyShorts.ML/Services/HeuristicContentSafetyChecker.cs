using MyShorts.ML.Interfaces;
using MyShorts.ML.Models;

namespace MyShorts.ML.Services;

public class HeuristicContentSafetyChecker : IContentSafetyChecker
{
    private static readonly HashSet<string> UnsafeKeywords = new(StringComparer.OrdinalIgnoreCase)
    {
        "violence", "gore", "explicit", "nsfw", "hate", "harassment",
        "dangerous", "self-harm", "weapons", "drugs", "abuse"
    };

    public Task<ContentSafetyResult> CheckSafetyAsync(VideoMetadata metadata, List<TagPrediction> tags, CancellationToken ct = default)
    {
        var result = new ContentSafetyResult { IsSafe = true, SafetyScore = 1.0f };
        var searchText = $"{metadata.Title} {metadata.Tags} {metadata.OriginalFileName}".ToLowerInvariant();

        foreach (var keyword in UnsafeKeywords)
        {
            if (searchText.Contains(keyword, StringComparison.OrdinalIgnoreCase))
            {
                result.Flags.Add($"Potential unsafe content: '{keyword}' detected in metadata");
                result.SafetyScore -= 0.2f;
            }
        }

        foreach (var tag in tags)
        {
            if (UnsafeKeywords.Contains(tag.Tag))
            {
                result.Flags.Add($"Unsafe tag detected: '{tag.Tag}'");
                result.SafetyScore -= 0.15f;
            }
        }

        result.SafetyScore = Math.Clamp(result.SafetyScore, 0f, 1f);
        result.IsSafe = result.SafetyScore >= 0.5f;

        return Task.FromResult(result);
    }
}

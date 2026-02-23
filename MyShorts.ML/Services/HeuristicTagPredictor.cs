using MyShorts.ML.Interfaces;
using MyShorts.ML.Models;

namespace MyShorts.ML.Services;

public class HeuristicTagPredictor : ITagPredictor
{
    private static readonly Dictionary<string, string[]> CategoryKeywords = new(StringComparer.OrdinalIgnoreCase)
    {
        ["comedy"] = new[] { "funny", "humor", "laugh", "comedy", "joke", "prank", "meme", "skit", "parody", "hilarious" },
        ["music"] = new[] { "music", "song", "dance", "beat", "remix", "dj", "concert", "singing", "rap", "pop" },
        ["gaming"] = new[] { "game", "gaming", "gameplay", "stream", "fortnite", "minecraft", "valorant", "cod", "gta", "esports" },
        ["education"] = new[] { "learn", "tutorial", "howto", "tips", "education", "explain", "lesson", "study", "course", "hack" },
        ["fitness"] = new[] { "workout", "fitness", "gym", "exercise", "yoga", "training", "muscle", "health", "cardio", "diet" },
        ["food"] = new[] { "food", "recipe", "cooking", "eat", "kitchen", "meal", "chef", "bake", "delicious", "restaurant" },
        ["travel"] = new[] { "travel", "vacation", "trip", "explore", "adventure", "destination", "hotel", "flight", "beach", "hike" },
        ["tech"] = new[] { "tech", "phone", "computer", "app", "software", "gadget", "review", "unbox", "apple", "android" },
        ["beauty"] = new[] { "makeup", "beauty", "skincare", "fashion", "style", "outfit", "hairstyle", "cosmetic", "nail", "grwm" },
        ["pets"] = new[] { "dog", "cat", "pet", "puppy", "kitten", "animal", "cute", "adorable", "rescue", "wildlife" },
        ["sports"] = new[] { "sports", "football", "basketball", "soccer", "baseball", "nfl", "nba", "goal", "highlights", "athlete" },
        ["motivation"] = new[] { "motivation", "inspire", "success", "mindset", "grind", "hustle", "quotes", "believe", "goals", "dream" },
        ["asmr"] = new[] { "asmr", "satisfying", "relaxing", "calm", "soothing", "sleep", "tingles", "whisper" },
        ["news"] = new[] { "news", "breaking", "politics", "update", "report", "world", "current", "event", "headline" },
        ["diy"] = new[] { "diy", "craft", "build", "create", "handmade", "project", "woodwork", "restore", "upcycle" }
    };

    public Task<List<TagPrediction>> PredictTagsAsync(VideoMetadata metadata, CancellationToken ct = default)
    {
        var searchText = $"{metadata.Title} {metadata.Tags} {metadata.OriginalFileName}".ToLowerInvariant();
        var tags = new List<TagPrediction>();

        foreach (var (category, keywords) in CategoryKeywords)
        {
            foreach (var keyword in keywords)
            {
                if (searchText.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                {
                    var existing = tags.FirstOrDefault(t => t.Category == category);
                    if (existing != null)
                    {
                        existing.Confidence = Math.Min(1.0f, existing.Confidence + 0.15f);
                    }
                    else
                    {
                        tags.Add(new TagPrediction
                        {
                            Tag = keyword,
                            Category = category,
                            Confidence = 0.6f
                        });
                    }
                }
            }
        }

        // Duration-based tags
        if (metadata.DurationSeconds > 0)
        {
            if (metadata.DurationSeconds <= 15)
                tags.Add(new TagPrediction { Tag = "ultra-short", Category = "format", Confidence = 0.9f });
            else if (metadata.DurationSeconds <= 30)
                tags.Add(new TagPrediction { Tag = "short", Category = "format", Confidence = 0.9f });
            else if (metadata.DurationSeconds <= 60)
                tags.Add(new TagPrediction { Tag = "standard-short", Category = "format", Confidence = 0.9f });
            else
                tags.Add(new TagPrediction { Tag = "long-form", Category = "format", Confidence = 0.9f });
        }

        // Aspect ratio detection
        if (metadata.Width > 0 && metadata.Height > 0)
        {
            var ratio = (float)metadata.Width / metadata.Height;
            if (ratio < 0.7f)
                tags.Add(new TagPrediction { Tag = "vertical-video", Category = "format", Confidence = 0.95f });
            else if (ratio > 1.5f)
                tags.Add(new TagPrediction { Tag = "horizontal-video", Category = "format", Confidence = 0.95f });
            else
                tags.Add(new TagPrediction { Tag = "square-video", Category = "format", Confidence = 0.95f });
        }

        // Resolution quality
        if (metadata.Height >= 2160)
            tags.Add(new TagPrediction { Tag = "4k", Category = "quality", Confidence = 0.95f });
        else if (metadata.Height >= 1080)
            tags.Add(new TagPrediction { Tag = "hd-1080p", Category = "quality", Confidence = 0.95f });
        else if (metadata.Height >= 720)
            tags.Add(new TagPrediction { Tag = "hd-720p", Category = "quality", Confidence = 0.95f });

        if (tags.Count == 0)
            tags.Add(new TagPrediction { Tag = "general", Category = "uncategorized", Confidence = 0.3f });

        return Task.FromResult(tags.OrderByDescending(t => t.Confidence).ToList());
    }
}

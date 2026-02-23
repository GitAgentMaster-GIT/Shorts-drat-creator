using Microsoft.EntityFrameworkCore;
using MyShorts.Data.Entities;

namespace MyShorts.Data.Repositories;

public class FeedbackRepository
{
    private readonly ShortsDbContext _db;

    public FeedbackRepository(ShortsDbContext db) => _db = db;

    public async Task<Feedback> CreateAsync(Feedback feedback, CancellationToken ct = default)
    {
        _db.Feedbacks.Add(feedback);
        await _db.SaveChangesAsync(ct);
        return feedback;
    }

    public async Task<List<Feedback>> GetByVideoAsync(Guid videoId, CancellationToken ct = default)
    {
        return await _db.Feedbacks
            .Where(f => f.VideoId == videoId)
            .OrderByDescending(f => f.CreatedAtUtc)
            .ToListAsync(ct);
    }

    public async Task<List<Feedback>> GetRecentFeedbackAsync(int count = 100, CancellationToken ct = default)
    {
        return await _db.Feedbacks
            .OrderByDescending(f => f.CreatedAtUtc)
            .Take(count)
            .Include(f => f.Video)
            .ToListAsync(ct);
    }

    public async Task<int> GetTotalFeedbackCountAsync(CancellationToken ct = default)
    {
        return await _db.Feedbacks.CountAsync(ct);
    }

    public async Task<double> GetAverageRatingAsync(FeedbackType type, CancellationToken ct = default)
    {
        var ratings = await _db.Feedbacks
            .Where(f => f.Type == type && f.UserRating.HasValue)
            .Select(f => (double)f.UserRating!.Value)
            .ToListAsync(ct);

        return ratings.Count > 0 ? ratings.Average() : 0;
    }
}

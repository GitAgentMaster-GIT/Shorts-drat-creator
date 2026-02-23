using Microsoft.EntityFrameworkCore;
using MyShorts.Data.Entities;

namespace MyShorts.Data.Repositories;

public class VideoRepository
{
    private readonly ShortsDbContext _db;

    public VideoRepository(ShortsDbContext db) => _db = db;

    public async Task<Video> CreateAsync(Video video, CancellationToken ct = default)
    {
        _db.Videos.Add(video);
        await _db.SaveChangesAsync(ct);
        return video;
    }

    public async Task<Video?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _db.Videos
            .Include(v => v.Derivatives)
            .Include(v => v.Labels)
            .Include(v => v.Jobs)
            .Include(v => v.Feedbacks)
            .FirstOrDefaultAsync(v => v.Id == id, ct);
    }

    public async Task<List<Video>> GetAllAsync(int page = 1, int pageSize = 50, CancellationToken ct = default)
    {
        return await _db.Videos
            .OrderByDescending(v => v.UploadedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(v => v.Labels)
            .Include(v => v.Derivatives)
            .ToListAsync(ct);
    }

    public async Task<List<Video>> GetByStatusAsync(VideoStatus status, CancellationToken ct = default)
    {
        return await _db.Videos
            .Where(v => v.Status == status)
            .OrderBy(v => v.UploadedAtUtc)
            .ToListAsync(ct);
    }

    public async Task UpdateAsync(Video video, CancellationToken ct = default)
    {
        _db.Videos.Update(video);
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var video = await _db.Videos.FindAsync(new object[] { id }, ct);
        if (video != null)
        {
            _db.Videos.Remove(video);
            await _db.SaveChangesAsync(ct);
        }
    }

    public async Task<int> GetTotalCountAsync(CancellationToken ct = default)
    {
        return await _db.Videos.CountAsync(ct);
    }

    public async Task<Dictionary<VideoStatus, int>> GetStatusCountsAsync(CancellationToken ct = default)
    {
        var videos = await _db.Videos.ToListAsync(ct);
        return videos
            .GroupBy(v => v.Status)
            .ToDictionary(g => g.Key, g => g.Count());
    }
}

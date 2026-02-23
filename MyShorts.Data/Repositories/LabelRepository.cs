using Microsoft.EntityFrameworkCore;
using MyShorts.Data.Entities;

namespace MyShorts.Data.Repositories;

public class LabelRepository
{
    private readonly ShortsDbContext _db;

    public LabelRepository(ShortsDbContext db) => _db = db;

    public async Task<Label> CreateAsync(Label label, CancellationToken ct = default)
    {
        _db.Labels.Add(label);
        await _db.SaveChangesAsync(ct);
        return label;
    }

    public async Task CreateBatchAsync(IEnumerable<Label> labels, CancellationToken ct = default)
    {
        _db.Labels.AddRange(labels);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<List<Label>> GetByVideoAsync(Guid videoId, CancellationToken ct = default)
    {
        return await _db.Labels
            .Where(l => l.VideoId == videoId)
            .OrderByDescending(l => l.Confidence)
            .ToListAsync(ct);
    }

    public async Task<List<Label>> GetByCategoryAsync(string category, CancellationToken ct = default)
    {
        return await _db.Labels
            .Where(l => l.Category == category)
            .OrderByDescending(l => l.Confidence)
            .ToListAsync(ct);
    }

    public async Task DeleteByVideoAsync(Guid videoId, LabelSource? source = null, CancellationToken ct = default)
    {
        var query = _db.Labels.Where(l => l.VideoId == videoId);
        if (source.HasValue)
            query = query.Where(l => l.Source == source.Value);

        _db.Labels.RemoveRange(await query.ToListAsync(ct));
        await _db.SaveChangesAsync(ct);
    }

    public async Task<Dictionary<string, int>> GetTagDistributionAsync(CancellationToken ct = default)
    {
        var labels = await _db.Labels.ToListAsync(ct);
        return labels
            .GroupBy(l => l.Name)
            .OrderByDescending(g => g.Count())
            .Take(100)
            .ToDictionary(g => g.Key, g => g.Count());
    }
}

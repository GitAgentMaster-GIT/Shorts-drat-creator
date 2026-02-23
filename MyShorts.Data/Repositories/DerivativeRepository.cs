using Microsoft.EntityFrameworkCore;
using MyShorts.Data.Entities;

namespace MyShorts.Data.Repositories;

public class DerivativeRepository
{
    private readonly ShortsDbContext _db;

    public DerivativeRepository(ShortsDbContext db) => _db = db;

    public async Task<Derivative> CreateAsync(Derivative derivative, CancellationToken ct = default)
    {
        _db.Derivatives.Add(derivative);
        await _db.SaveChangesAsync(ct);
        return derivative;
    }

    public async Task CreateBatchAsync(IEnumerable<Derivative> derivatives, CancellationToken ct = default)
    {
        _db.Derivatives.AddRange(derivatives);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<List<Derivative>> GetByVideoAsync(Guid videoId, DerivativeType? type = null, CancellationToken ct = default)
    {
        var query = _db.Derivatives.Where(d => d.VideoId == videoId);
        if (type.HasValue)
            query = query.Where(d => d.Type == type.Value);

        return await query.OrderBy(d => d.StartTimeSeconds).ToListAsync(ct);
    }

    public async Task<Derivative?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _db.Derivatives.FindAsync(new object[] { id }, ct);
    }
}

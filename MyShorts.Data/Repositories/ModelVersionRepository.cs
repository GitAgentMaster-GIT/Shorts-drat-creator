using Microsoft.EntityFrameworkCore;
using MyShorts.Data.Entities;

namespace MyShorts.Data.Repositories;

public class ModelVersionRepository
{
    private readonly ShortsDbContext _db;

    public ModelVersionRepository(ShortsDbContext db) => _db = db;

    public async Task<ModelVersion> CreateAsync(ModelVersion model, CancellationToken ct = default)
    {
        _db.ModelVersions.Add(model);
        await _db.SaveChangesAsync(ct);
        return model;
    }

    public async Task<ModelVersion?> GetActiveByTypeAsync(ModelType type, CancellationToken ct = default)
    {
        return await _db.ModelVersions
            .Where(m => m.Type == type && m.IsActive)
            .OrderByDescending(m => m.TrainedAtUtc)
            .FirstOrDefaultAsync(ct);
    }

    public async Task<List<ModelVersion>> GetAllAsync(CancellationToken ct = default)
    {
        return await _db.ModelVersions
            .OrderByDescending(m => m.TrainedAtUtc)
            .ToListAsync(ct);
    }

    public async Task SetActiveVersionAsync(Guid modelId, CancellationToken ct = default)
    {
        var model = await _db.ModelVersions.FindAsync(new object[] { modelId }, ct);
        if (model == null) return;

        var sameType = await _db.ModelVersions
            .Where(m => m.Type == model.Type && m.IsActive)
            .ToListAsync(ct);

        foreach (var m in sameType)
            m.IsActive = false;

        model.IsActive = true;
        await _db.SaveChangesAsync(ct);
    }

    public async Task UpdateMetricsAsync(Guid modelId, float? accuracy, float? f1, int feedbackSamples, CancellationToken ct = default)
    {
        var model = await _db.ModelVersions.FindAsync(new object[] { modelId }, ct);
        if (model != null)
        {
            if (accuracy.HasValue) model.Accuracy = accuracy;
            if (f1.HasValue) model.F1Score = f1;
            model.FeedbackSamplesUsed = feedbackSamples;
            await _db.SaveChangesAsync(ct);
        }
    }
}

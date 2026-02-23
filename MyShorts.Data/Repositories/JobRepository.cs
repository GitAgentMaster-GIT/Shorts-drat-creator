using Microsoft.EntityFrameworkCore;
using MyShorts.Data.Entities;

namespace MyShorts.Data.Repositories;

public class JobRepository
{
    private readonly ShortsDbContext _db;

    public JobRepository(ShortsDbContext db) => _db = db;

    public async Task<Job> CreateAsync(Job job, CancellationToken ct = default)
    {
        _db.Jobs.Add(job);
        await _db.SaveChangesAsync(ct);
        return job;
    }

    public async Task<Job?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _db.Jobs
            .Include(j => j.Video)
            .FirstOrDefaultAsync(j => j.Id == id, ct);
    }

    public async Task<List<Job>> GetPendingJobsAsync(int batchSize = 10, CancellationToken ct = default)
    {
        return await _db.Jobs
            .Where(j => j.Status == JobStatus.Pending)
            .OrderBy(j => j.CreatedAtUtc)
            .Take(batchSize)
            .Include(j => j.Video)
            .ToListAsync(ct);
    }

    public async Task<List<Job>> GetJobsByVideoAsync(Guid videoId, CancellationToken ct = default)
    {
        return await _db.Jobs
            .Where(j => j.VideoId == videoId)
            .OrderByDescending(j => j.CreatedAtUtc)
            .ToListAsync(ct);
    }

    public async Task<Job?> ClaimNextPendingAsync(CancellationToken ct = default)
    {
        var job = await _db.Jobs
            .Where(j => j.Status == JobStatus.Pending)
            .OrderBy(j => j.CreatedAtUtc)
            .FirstOrDefaultAsync(ct);

        if (job != null)
        {
            job.Status = JobStatus.Running;
            job.StartedAtUtc = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);
        }

        return job;
    }

    public async Task MarkCompletedAsync(Guid jobId, string? modelVersion = null, CancellationToken ct = default)
    {
        var job = await _db.Jobs.FindAsync(new object[] { jobId }, ct);
        if (job != null)
        {
            job.Status = JobStatus.Completed;
            job.CompletedAtUtc = DateTime.UtcNow;
            job.ModelVersionUsed = modelVersion;
            await _db.SaveChangesAsync(ct);
        }
    }

    public async Task MarkFailedAsync(Guid jobId, string error, CancellationToken ct = default)
    {
        var job = await _db.Jobs.FindAsync(new object[] { jobId }, ct);
        if (job != null)
        {
            job.Status = JobStatus.Failed;
            job.CompletedAtUtc = DateTime.UtcNow;
            job.ErrorMessage = error;
            job.RetryCount++;
            if (job.RetryCount < job.MaxRetries)
            {
                job.Status = JobStatus.Pending;
                job.CompletedAtUtc = null;
                job.StartedAtUtc = null;
            }
            await _db.SaveChangesAsync(ct);
        }
    }
}

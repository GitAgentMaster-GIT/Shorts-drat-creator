using MyShorts.Data.Entities;
using MyShorts.Data.Repositories;
using MyShorts.Tests.Helpers;

namespace MyShorts.Tests.Data;

public class JobRepositoryTests
{
    [Fact]
    public async Task CreateAsync_StoresJob()
    {
        using var db = TestDbFactory.CreateInMemory();
        var videoRepo = new VideoRepository(db);
        var jobRepo = new JobRepository(db);
        var video = TestDbFactory.CreateTestVideo();
        await videoRepo.CreateAsync(video);

        var job = new Job { VideoId = video.Id, Type = JobType.FullPipeline };
        var result = await jobRepo.CreateAsync(job);

        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal(JobStatus.Pending, result.Status);
    }

    [Fact]
    public async Task ClaimNextPendingAsync_SetsRunningStatus()
    {
        using var db = TestDbFactory.CreateInMemory();
        var videoRepo = new VideoRepository(db);
        var jobRepo = new JobRepository(db);
        var video = TestDbFactory.CreateTestVideo();
        await videoRepo.CreateAsync(video);
        await jobRepo.CreateAsync(new Job { VideoId = video.Id, Type = JobType.FullPipeline });

        var claimed = await jobRepo.ClaimNextPendingAsync();

        Assert.NotNull(claimed);
        Assert.Equal(JobStatus.Running, claimed.Status);
        Assert.NotNull(claimed.StartedAtUtc);
    }

    [Fact]
    public async Task ClaimNextPendingAsync_NoPendingJobs_ReturnsNull()
    {
        using var db = TestDbFactory.CreateInMemory();
        var jobRepo = new JobRepository(db);

        var claimed = await jobRepo.ClaimNextPendingAsync();

        Assert.Null(claimed);
    }

    [Fact]
    public async Task MarkCompletedAsync_SetsCompletedStatus()
    {
        using var db = TestDbFactory.CreateInMemory();
        var videoRepo = new VideoRepository(db);
        var jobRepo = new JobRepository(db);
        var video = TestDbFactory.CreateTestVideo();
        await videoRepo.CreateAsync(video);
        var job = await jobRepo.CreateAsync(new Job { VideoId = video.Id, Type = JobType.FullPipeline });

        await jobRepo.MarkCompletedAsync(job.Id, "1.0.0-test");
        var result = await jobRepo.GetByIdAsync(job.Id);

        Assert.NotNull(result);
        Assert.Equal(JobStatus.Completed, result.Status);
        Assert.NotNull(result.CompletedAtUtc);
        Assert.Equal("1.0.0-test", result.ModelVersionUsed);
    }

    [Fact]
    public async Task MarkFailedAsync_WithRetries_ResetsToPending()
    {
        using var db = TestDbFactory.CreateInMemory();
        var videoRepo = new VideoRepository(db);
        var jobRepo = new JobRepository(db);
        var video = TestDbFactory.CreateTestVideo();
        await videoRepo.CreateAsync(video);
        var job = await jobRepo.CreateAsync(new Job { VideoId = video.Id, Type = JobType.FullPipeline, MaxRetries = 3 });

        await jobRepo.MarkFailedAsync(job.Id, "Test error");
        var result = await jobRepo.GetByIdAsync(job.Id);

        Assert.NotNull(result);
        Assert.Equal(JobStatus.Pending, result.Status); // Reset for retry
        Assert.Equal(1, result.RetryCount);
    }
}

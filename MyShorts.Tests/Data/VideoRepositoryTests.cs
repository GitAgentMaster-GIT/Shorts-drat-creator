using MyShorts.Data.Entities;
using MyShorts.Data.Repositories;
using MyShorts.Tests.Helpers;

namespace MyShorts.Tests.Data;

public class VideoRepositoryTests
{
    [Fact]
    public async Task CreateAsync_StoresVideo_ReturnsWithId()
    {
        using var db = TestDbFactory.CreateInMemory();
        var repo = new VideoRepository(db);
        var video = TestDbFactory.CreateTestVideo();

        var result = await repo.CreateAsync(video);

        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal(video.Title, result.Title);
    }

    [Fact]
    public async Task GetByIdAsync_ExistingVideo_ReturnsWithRelations()
    {
        using var db = TestDbFactory.CreateInMemory();
        var repo = new VideoRepository(db);
        var video = TestDbFactory.CreateTestVideo();
        await repo.CreateAsync(video);

        var result = await repo.GetByIdAsync(video.Id);

        Assert.NotNull(result);
        Assert.Equal(video.Id, result.Id);
        Assert.NotNull(result.Labels);
        Assert.NotNull(result.Jobs);
    }

    [Fact]
    public async Task GetByIdAsync_NonExistent_ReturnsNull()
    {
        using var db = TestDbFactory.CreateInMemory();
        var repo = new VideoRepository(db);

        var result = await repo.GetByIdAsync(Guid.NewGuid());

        Assert.Null(result);
    }

    [Fact]
    public async Task GetAllAsync_WithPagination_ReturnsCorrectPage()
    {
        using var db = TestDbFactory.CreateInMemory();
        var repo = new VideoRepository(db);

        for (int i = 0; i < 15; i++)
            await repo.CreateAsync(TestDbFactory.CreateTestVideo($"Video {i}"));

        var page1 = await repo.GetAllAsync(1, 10);
        var page2 = await repo.GetAllAsync(2, 10);

        Assert.Equal(10, page1.Count);
        Assert.Equal(5, page2.Count);
    }

    [Fact]
    public async Task GetByStatusAsync_FiltersCorrectly()
    {
        using var db = TestDbFactory.CreateInMemory();
        var repo = new VideoRepository(db);
        await repo.CreateAsync(TestDbFactory.CreateTestVideo(status: VideoStatus.Queued));
        await repo.CreateAsync(TestDbFactory.CreateTestVideo(status: VideoStatus.Queued));
        await repo.CreateAsync(TestDbFactory.CreateTestVideo(status: VideoStatus.Analyzed));

        var queued = await repo.GetByStatusAsync(VideoStatus.Queued);
        var analyzed = await repo.GetByStatusAsync(VideoStatus.Analyzed);

        Assert.Equal(2, queued.Count);
        Assert.Single(analyzed);
    }

    [Fact]
    public async Task DeleteAsync_RemovesVideo()
    {
        using var db = TestDbFactory.CreateInMemory();
        var repo = new VideoRepository(db);
        var video = TestDbFactory.CreateTestVideo();
        await repo.CreateAsync(video);

        await repo.DeleteAsync(video.Id);
        var result = await repo.GetByIdAsync(video.Id);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetStatusCountsAsync_ReturnsGroupedCounts()
    {
        using var db = TestDbFactory.CreateInMemory();
        var repo = new VideoRepository(db);
        await repo.CreateAsync(TestDbFactory.CreateTestVideo(status: VideoStatus.Queued));
        await repo.CreateAsync(TestDbFactory.CreateTestVideo(status: VideoStatus.Queued));
        await repo.CreateAsync(TestDbFactory.CreateTestVideo(status: VideoStatus.Analyzed));
        await repo.CreateAsync(TestDbFactory.CreateTestVideo(status: VideoStatus.Failed));

        var counts = await repo.GetStatusCountsAsync();

        Assert.Equal(2, counts[VideoStatus.Queued]);
        Assert.Equal(1, counts[VideoStatus.Analyzed]);
        Assert.Equal(1, counts[VideoStatus.Failed]);
    }
}

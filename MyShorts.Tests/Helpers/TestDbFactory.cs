using Microsoft.EntityFrameworkCore;
using MyShorts.Data;
using MyShorts.Data.Entities;

namespace MyShorts.Tests.Helpers;

public static class TestDbFactory
{
    public static ShortsDbContext CreateInMemory(string? dbName = null)
    {
        var options = new DbContextOptionsBuilder<ShortsDbContext>()
            .UseInMemoryDatabase(dbName ?? Guid.NewGuid().ToString())
            .Options;

        var db = new ShortsDbContext(options);
        db.Database.EnsureCreated();
        return db;
    }

    public static Video CreateTestVideo(
        string title = "Test Video",
        string tags = "funny,comedy",
        double duration = 25.0,
        int width = 1080,
        int height = 1920,
        VideoStatus status = VideoStatus.Uploaded)
    {
        return new Video
        {
            Id = Guid.NewGuid(),
            Title = title,
            Tags = tags,
            OriginalFileName = $"{title.Replace(" ", "_")}.mp4",
            StoragePath = $"/test/storage/{Guid.NewGuid()}.mp4",
            FileSizeBytes = 5_000_000,
            DurationSeconds = duration,
            Width = width,
            Height = height,
            ContentType = "video/mp4",
            Status = status
        };
    }
}

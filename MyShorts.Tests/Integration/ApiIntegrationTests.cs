using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyShorts.API.DTOs;
using MyShorts.Data;

namespace MyShorts.Tests.Integration;

public class ApiIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public ApiIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                // Replace DB with in-memory for tests
                var descriptor = services.SingleOrDefault(
                    d => d.ServiceType == typeof(DbContextOptions<ShortsDbContext>));
                if (descriptor != null)
                    services.Remove(descriptor);

                services.AddDbContext<ShortsDbContext>(opts =>
                    opts.UseInMemoryDatabase("IntegrationTests"));
            });
        }).CreateClient();
    }

    [Fact]
    public async Task HealthEndpoint_ReturnsHealthy()
    {
        var response = await _client.GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Healthy", body);
    }

    [Fact]
    public async Task DashboardEndpoint_ReturnsStats()
    {
        var response = await _client.GetAsync("/api/dashboard");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var dashboard = await response.Content.ReadFromJsonAsync<DashboardResponse>();
        Assert.NotNull(dashboard);
        Assert.NotNull(dashboard.ModelEvaluation);
    }

    [Fact]
    public async Task VideosEndpoint_ReturnsEmptyList()
    {
        var response = await _client.GetAsync("/api/videos");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var list = await response.Content.ReadFromJsonAsync<VideoListResponse>();
        Assert.NotNull(list);
        Assert.Equal(0, list.TotalCount);
    }

    [Fact]
    public async Task GetVideo_NonExistent_Returns404()
    {
        var response = await _client.GetAsync($"/api/videos/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UploadEndpoint_NoFile_Returns400()
    {
        var content = new MultipartFormDataContent();
        var response = await _client.PostAsync("/api/videos/upload", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PreviewAnalysis_ReturnsResults()
    {
        var request = new
        {
            title = "Funny cat compilation",
            tags = "comedy,pets,cute",
            durationSeconds = 15.0,
            width = 1080,
            height = 1920,
            fileSizeBytes = 5000000L
        };

        var response = await _client.PostAsJsonAsync("/api/analysis/preview", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<AnalysisResultDto>();
        Assert.NotNull(result);
        Assert.NotEmpty(result.Tags);
        Assert.True(result.ViralityScore > 0);
        Assert.True(result.EngagementScore > 0);
    }

    [Fact]
    public async Task DashboardModels_ReturnsSeedModels()
    {
        var response = await _client.GetAsync("/api/dashboard/models");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var models = await response.Content.ReadFromJsonAsync<List<ModelVersionDto>>();
        Assert.NotNull(models);
    }

    [Fact]
    public async Task PendingJobs_ReturnsEmptyInitially()
    {
        var response = await _client.GetAsync("/api/jobs/pending");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var jobs = await response.Content.ReadFromJsonAsync<List<JobDto>>();
        Assert.NotNull(jobs);
        Assert.Empty(jobs);
    }
}

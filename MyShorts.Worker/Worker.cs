using MyShorts.Data.Repositories;
using MyShorts.Worker.Services;

namespace MyShorts.Worker;

public class Worker : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<Worker> _logger;
    private readonly TimeSpan _pollInterval = TimeSpan.FromSeconds(5);

    public Worker(IServiceProvider services, ILogger<Worker> logger)
    {
        _services = services;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("MyShortsAI Worker started. Polling for jobs every {Interval}s...", _pollInterval.TotalSeconds);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _services.CreateScope();
                var jobRepo = scope.ServiceProvider.GetRequiredService<JobRepository>();
                var pipeline = scope.ServiceProvider.GetRequiredService<VideoProcessingPipeline>();

                var job = await jobRepo.ClaimNextPendingAsync(stoppingToken);

                if (job != null)
                {
                    _logger.LogInformation("Claimed job {JobId} (type: {Type}) for video {VideoId}",
                        job.Id, job.Type, job.VideoId);

                    await pipeline.ProcessJobAsync(job, stoppingToken);
                }
                else
                {
                    await Task.Delay(_pollInterval, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error in worker loop. Retrying in {Interval}s...", _pollInterval.TotalSeconds);
                await Task.Delay(_pollInterval, stoppingToken);
            }
        }

        _logger.LogInformation("MyShortsAI Worker stopped.");
    }
}

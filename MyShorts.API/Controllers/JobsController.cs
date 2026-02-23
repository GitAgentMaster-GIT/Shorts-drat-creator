using Microsoft.AspNetCore.Mvc;
using MyShorts.API.DTOs;
using MyShorts.Data.Repositories;

namespace MyShorts.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class JobsController : ControllerBase
{
    private readonly JobRepository _jobRepo;

    public JobsController(JobRepository jobRepo)
    {
        _jobRepo = jobRepo;
    }

    /// <summary>
    /// Get job status by ID.
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<JobDto>> GetById(Guid id, CancellationToken ct)
    {
        var job = await _jobRepo.GetByIdAsync(id, ct);
        if (job == null)
            return NotFound(new { error = $"Job {id} not found." });

        return Ok(new JobDto
        {
            Id = job.Id,
            Type = job.Type.ToString(),
            Status = job.Status.ToString(),
            CreatedAtUtc = job.CreatedAtUtc,
            CompletedAtUtc = job.CompletedAtUtc,
            ErrorMessage = job.ErrorMessage
        });
    }

    /// <summary>
    /// Get all jobs for a specific video.
    /// </summary>
    [HttpGet("video/{videoId:guid}")]
    public async Task<ActionResult<List<JobDto>>> GetByVideo(Guid videoId, CancellationToken ct)
    {
        var jobs = await _jobRepo.GetJobsByVideoAsync(videoId, ct);
        return Ok(jobs.Select(j => new JobDto
        {
            Id = j.Id,
            Type = j.Type.ToString(),
            Status = j.Status.ToString(),
            CreatedAtUtc = j.CreatedAtUtc,
            CompletedAtUtc = j.CompletedAtUtc,
            ErrorMessage = j.ErrorMessage
        }).ToList());
    }

    /// <summary>
    /// Get currently pending jobs.
    /// </summary>
    [HttpGet("pending")]
    public async Task<ActionResult<List<JobDto>>> GetPending(
        [FromQuery] int limit = 20,
        CancellationToken ct = default)
    {
        var jobs = await _jobRepo.GetPendingJobsAsync(limit, ct);
        return Ok(jobs.Select(j => new JobDto
        {
            Id = j.Id,
            Type = j.Type.ToString(),
            Status = j.Status.ToString(),
            CreatedAtUtc = j.CreatedAtUtc,
            CompletedAtUtc = j.CompletedAtUtc,
            ErrorMessage = j.ErrorMessage
        }).ToList());
    }
}

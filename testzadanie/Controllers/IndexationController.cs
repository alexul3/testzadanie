using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Orchestrator.Models.DTOs;
using Orchestrator.Models.Entities;
using Orchestrator.Services.Orchestration;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;

namespace Orchestrator.Controllers;

[ApiController]
[Route("api/indexation")]
public class IndexationController : ControllerBase
{
    private readonly IJobOrchestrator _jobOrchestrator;
    private readonly ICorrelationContext _correlationContext;
    private readonly ILogger<IndexationController> _logger;

    public IndexationController(IJobOrchestrator jobOrchestrator, ICorrelationContext correlationContext, ILogger<IndexationController> logger)
    {
        _jobOrchestrator = jobOrchestrator;
        _correlationContext = correlationContext;
        _logger = logger;
    }

    [HttpPost("start")]
    public async Task<ActionResult<Guid>> StartIndexation([FromBody] StartIndexationRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var jobId = await _jobOrchestrator.StartIndexationAsync(request.SourceId, request.Path, _correlationContext.CorrelationId, cancellationToken);
        _logger.LogInformation("Started indexation for source {SourceId}, job {JobId}", request.SourceId, jobId);
        return CreatedAtAction(nameof(GetStatus), new { jobId }, jobId);
    }

    [HttpGet("status/{jobId}")]
    public async Task<ActionResult<JobStatusResponse>> GetStatus(Guid jobId)
    {
        var job = await _jobOrchestrator.GetJobStatusAsync(jobId);
        if (job == null)
            return NotFound();

        return Ok(MapToResponse(job));
    }

    [HttpGet("sources/{sourceId}/jobs")]
    public async Task<ActionResult> GetJobsBySource(string sourceId)
    {
        var jobs = await _jobOrchestrator.GetJobsBySourceAsync(sourceId);
        var response = jobs.Select(MapToResponse);
        return Ok(response);
    }

    [HttpPost("cancel/{jobId}")]
    public async Task<ActionResult> CancelJob(Guid jobId, CancellationToken cancellationToken)
    {
        var cancelled = await _jobOrchestrator.CancelJobAsync(jobId, cancellationToken);
        if (!cancelled)
            return NotFound();
        return Ok();
    }

    private static JobStatusResponse MapToResponse(Job job)
    {
        return new JobStatusResponse
        {
            JobId = job.Id,
            SourceId = job.SourceId,
            Status = job.Status,
            CreatedAt = job.CreatedAt,
            StartedAt = job.StartedAt,
            CompletedAt = job.CompletedAt,
            ErrorMessage = job.ErrorMessage,
            TotalFiles = job.Details?.TotalFiles,
            ProcessedFiles = job.Details?.ProcessedFiles,
            Errors = job.Details?.Errors?.Select(e => new FileErrorDto { FilePath = e.FilePath, Error = e.Error }).ToList()
        };
    }
}
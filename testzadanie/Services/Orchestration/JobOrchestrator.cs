using Microsoft.Extensions.Logging;
using Orchestrator.Models;
using Orchestrator.Models.Entities;
using Orchestrator.Repositories;
using System.Threading.Channels;

namespace Orchestrator.Services.Orchestration;

public interface IJobOrchestrator
{
    Task<Guid> StartIndexationAsync(string sourceId, string sourcePath, CancellationToken cancellationToken = default);
    Task<Job> GetJobStatusAsync(Guid jobId);
    Task<IEnumerable<Job>> GetJobsBySourceAsync(string sourceId);
    Task<bool> CancelJobAsync(Guid jobId, CancellationToken cancellationToken = default);
}

public class JobOrchestrator : IJobOrchestrator
{
    private readonly IJobRepository _jobRepository;
    private readonly IJobQueue _jobQueue;
    private readonly ILogger<JobOrchestrator> _logger;

    public JobOrchestrator(IJobRepository jobRepository, IJobQueue jobQueue, ILogger<JobOrchestrator> logger)
    {
        _jobRepository = jobRepository;
        _jobQueue = jobQueue;
        _logger = logger;
    }

    public async Task<Guid> StartIndexationAsync(string sourceId, string sourcePath, CancellationToken cancellationToken = default)
    {
        var existingJobs = await _jobRepository.GetJobsBySourceAsync(sourceId);
        var activeJob = existingJobs.FirstOrDefault(j => j.Status == JobStatus.Pending || j.Status == JobStatus.Running);
        if (activeJob != null)
        {
            _logger.LogInformation("Active job {JobId} already exists for source {SourceId}. Returning existing job.", activeJob.Id, sourceId);
            return activeJob.Id;
        }

        var job = new Job
        {
            Id = Guid.NewGuid(),
            SourceId = sourceId,
            Status = JobStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            Details = new JobDetails()
        };
        await _jobRepository.AddJobAsync(job);
        _logger.LogInformation("Created job {JobId} for source {SourceId}", job.Id, sourceId);

        await _jobQueue.QueueJobAsync(new JobTask { JobId = job.Id, SourceId = sourceId, SourcePath = sourcePath }, cancellationToken);

        return job.Id;
    }

    public async Task<Job> GetJobStatusAsync(Guid jobId) => await _jobRepository.GetJobAsync(jobId);

    public async Task<IEnumerable<Job>> GetJobsBySourceAsync(string sourceId) => await _jobRepository.GetJobsBySourceAsync(sourceId);

    public async Task<bool> CancelJobAsync(Guid jobId, CancellationToken cancellationToken = default)
    {
        var job = await _jobRepository.GetJobAsync(jobId);
        if (job == null) return false;

        if (job.Status == JobStatus.Pending || job.Status == JobStatus.Running)
        {
            job.Status = JobStatus.Cancelled;
            job.CompletedAt = DateTime.UtcNow;
            await _jobRepository.UpdateJobAsync(job);
            _logger.LogInformation("Job {JobId} cancelled", jobId);
            return true;
        }
        return false;
    }
}

public class InMemoryJobQueue : IJobQueue
{
    private readonly Channel<JobTask> _channel = Channel.CreateUnbounded<JobTask>();
    public async Task QueueJobAsync(JobTask jobTask, CancellationToken cancellationToken) =>
        await _channel.Writer.WriteAsync(jobTask, cancellationToken);
    public async Task<JobTask> DequeueAsync(CancellationToken cancellationToken) =>
        await _channel.Reader.ReadAsync(cancellationToken);
}
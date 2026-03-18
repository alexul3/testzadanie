using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Orchestrator.Models.Entities;

namespace Orchestrator.Repositories;

public class InMemoryJobRepository : IJobRepository
{
    private readonly ConcurrentDictionary<Guid, Job> _jobs = new();

    public Task<Job?> GetJobAsync(Guid jobId)
    {
        _jobs.TryGetValue(jobId, out var job);
        return Task.FromResult(job);
    }

    public Task<IEnumerable<Job>> GetJobsBySourceAsync(string sourceId)
    {
        var jobs = _jobs.Values.Where(j => j.SourceId == sourceId).ToList();
        return Task.FromResult(jobs.AsEnumerable());
    }

    public Task AddJobAsync(Job job)
    {
        _jobs[job.Id] = job;
        return Task.CompletedTask;
    }

    public Task UpdateJobAsync(Job job)
    {
        _jobs[job.Id] = job;
        return Task.CompletedTask;
    }
}
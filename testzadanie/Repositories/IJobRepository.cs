using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Orchestrator.Models.Entities;

namespace Orchestrator.Repositories;

public interface IJobRepository
{
    Task<Job?> GetJobAsync(Guid jobId);
    Task<IEnumerable<Job>> GetJobsBySourceAsync(string sourceId);
    Task AddJobAsync(Job job);
    Task UpdateJobAsync(Job job);
}
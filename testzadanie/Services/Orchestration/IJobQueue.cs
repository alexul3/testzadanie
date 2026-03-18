using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace Orchestrator.Services.Orchestration;

public interface IJobQueue
{
    Task QueueJobAsync(JobTask jobTask, CancellationToken cancellationToken);
    Task<JobTask> DequeueAsync(CancellationToken cancellationToken);
}

public class JobTask
{
    public Guid JobId { get; set; }
    public string SourceId { get; set; } = string.Empty;
    public string SourcePath { get; set; } = string.Empty;
    public string CorrelationId { get; set; } = string.Empty;
}
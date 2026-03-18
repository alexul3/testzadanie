using System;
using System.Collections.Generic;

namespace Orchestrator.Models.Entities;

public class Job
{
    public Guid Id { get; set; }
    public string SourceId { get; set; } = string.Empty;
    public JobStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? ErrorMessage { get; set; }
    public JobDetails? Details { get; set; }
}

public class JobDetails
{
    public int TotalFiles { get; set; }
    public int ProcessedFiles { get; set; }
    public List<FileError>? Errors { get; set; }
}

public class FileError
{
    public string FilePath { get; set; } = string.Empty;
    public string Error { get; set; } = string.Empty;
}

public enum JobStatus
{
    Pending,
    Running,
    Completed,
    Failed,
    PartiallyCompleted,
    Cancelled
}
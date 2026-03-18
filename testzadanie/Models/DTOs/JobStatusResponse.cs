using System;
using System.Collections.Generic;
using Orchestrator.Models.Entities;

namespace Orchestrator.Models.DTOs;

public class JobStatusResponse
{
    public Guid JobId { get; set; }
    public string SourceId { get; set; } = string.Empty;
    public JobStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? ErrorMessage { get; set; }
    public int? TotalFiles { get; set; }
    public int? ProcessedFiles { get; set; }
    public List<FileErrorDto>? Errors { get; set; }
}

public class FileErrorDto
{
    public string FilePath { get; set; } = string.Empty;
    public string Error { get; set; } = string.Empty;
}
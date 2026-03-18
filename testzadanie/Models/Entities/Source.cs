using System;
using System.Collections.Generic;

namespace Orchestrator.Models.Entities;

public class Source
{
    public string Id { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public List<Job> Jobs { get; set; } = new();
}
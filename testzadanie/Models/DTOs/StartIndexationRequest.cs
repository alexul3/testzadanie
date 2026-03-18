using System.ComponentModel.DataAnnotations;

namespace Orchestrator.Models.DTOs;

public class StartIndexationRequest
{
    [Required]
    public string SourceId { get; set; } = string.Empty;

    [Required]
    public string Path { get; set; } = string.Empty;
}
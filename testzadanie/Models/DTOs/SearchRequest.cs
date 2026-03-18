using System.ComponentModel.DataAnnotations;

namespace Orchestrator.Models.DTOs;

public class SearchRequest
{
    [Required]
    public string Query { get; set; } = string.Empty;
}
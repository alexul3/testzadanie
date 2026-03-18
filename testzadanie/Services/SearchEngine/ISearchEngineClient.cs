namespace Orchestrator.Services.SearchEngine;

public interface ISearchEngineClient
{
    Task<IndexationResult> StartIndexationAsync(string sourceId, string sourcePath, CancellationToken cancellationToken = default);
    Task<ExternalJobStatus> GetIndexationStatusAsync(string externalJobId, CancellationToken cancellationToken = default);
    Task<SearchResult> SearchAsync(string query, CancellationToken cancellationToken = default);
    Task<bool> CancelIndexationAsync(string externalJobId, CancellationToken cancellationToken = default);
}

public class IndexationResult
{
    public string ExternalJobId { get; set; }
    public bool Accepted { get; set; }
    public string? ErrorMessage { get; set; }
}

public class ExternalJobStatus
{
    public string ExternalJobId { get; set; }
    public ExternalJobState State { get; set; }
    public int? ProcessedFiles { get; set; }
    public int? TotalFiles { get; set; }
    public List<ExternalFileError>? Errors { get; set; }
    public string? ErrorMessage { get; set; }
}

public enum ExternalJobState
{
    Pending,
    Running,
    Completed,
    Failed,
    PartiallyCompleted,
    Cancelled
}

public class ExternalFileError
{
    public string FilePath { get; set; }
    public string Error { get; set; }
}

public class SearchResult
{
    public List<SearchItem> Items { get; set; }
}

public class SearchItem
{
    public string FileName { get; set; }
    public string Path { get; set; }
}
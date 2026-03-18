using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace Orchestrator.Services.SearchEngine.Mock;

public class MockSearchEngineClient : ISearchEngineClient
{
    private readonly ILogger<MockSearchEngineClient> _logger;
    private static readonly Random _random = new();
    private readonly Dictionary<string, (ExternalJobStatus status, DateTime lastUpdated)> _jobs = new();

    public MockSearchEngineClient(ILogger<MockSearchEngineClient> logger)
    {
        _logger = logger;
    }

    public Task<IndexationResult> StartIndexationAsync(string sourceId, string sourcePath, CancellationToken cancellationToken)
    {
        // Имитируем принятие задачи с возможной ошибкой (10% отказ)
        if (_random.NextDouble() < 0.1)
        {
            return Task.FromResult(new IndexationResult
            {
                Accepted = false,
                ErrorMessage = "External search engine is busy"
            });
        }

        var externalJobId = Guid.NewGuid().ToString();
        var status = new ExternalJobStatus
        {
            ExternalJobId = externalJobId,
            State = ExternalJobState.Pending,
            TotalFiles = _random.Next(10, 100)
        };
        _jobs[externalJobId] = (status, DateTime.UtcNow);

        _logger.LogInformation("Mock: Started external job {ExternalJobId} for source {SourceId}", externalJobId, sourceId);
        return Task.FromResult(new IndexationResult
        {
            ExternalJobId = externalJobId,
            Accepted = true
        });
    }

    public Task<ExternalJobStatus> GetIndexationStatusAsync(string externalJobId, CancellationToken cancellationToken)
    {
        if (!_jobs.TryGetValue(externalJobId, out var entry))
        {
            return Task.FromResult(new ExternalJobStatus
            {
                ExternalJobId = externalJobId,
                State = ExternalJobState.Failed,
                ErrorMessage = "Job not found"
            });
        }

        var (status, lastUpdated) = entry;
        // Имитируем прогресс
        if (status.State == ExternalJobState.Pending && (DateTime.UtcNow - lastUpdated).TotalSeconds > 2)
        {
            status.State = ExternalJobState.Running;
            status.ProcessedFiles = 0;
            _jobs[externalJobId] = (status, DateTime.UtcNow);
        }
        else if (status.State == ExternalJobState.Running)
        {
            // Продвигаем прогресс
            status.ProcessedFiles = Math.Min(status.ProcessedFiles.GetValueOrDefault() + _random.Next(5, 20), status.TotalFiles.GetValueOrDefault());
            if (status.ProcessedFiles >= status.TotalFiles)
            {
                // Имитация частичных ошибок (10% файлов с ошибками)
                if (_random.NextDouble() < 0.3)
                {
                    status.State = ExternalJobState.PartiallyCompleted;
                    status.Errors = Enumerable.Range(0, _random.Next(1, 5))
                        .Select(i => new ExternalFileError { FilePath = $"file{i}.txt", Error = "Access denied" })
                        .ToList();
                }
                else
                {
                    status.State = ExternalJobState.Completed;
                }
            }
            _jobs[externalJobId] = (status, DateTime.UtcNow);
        }

        return Task.FromResult(status);
    }

    public Task<SearchResult> SearchAsync(string query, CancellationToken cancellationToken)
    {
        // Заглушка: возвращаем фиктивные результаты
        var results = new List<SearchItem>
        {
            new() { FileName = "doc1.pdf", Path = "/docs/doc1.pdf" },
            new() { FileName = "doc2.txt", Path = "/docs/doc2.txt" },
            new() { FileName = "image.jpg", Path = "/images/image.jpg" }
        };
        return Task.FromResult(new SearchResult { Items = results });
    }

    public Task<bool> CancelIndexationAsync(string externalJobId, CancellationToken cancellationToken)
    {
        if (_jobs.TryGetValue(externalJobId, out var entry))
        {
            var (status, _) = entry;
            if (status.State == ExternalJobState.Pending || status.State == ExternalJobState.Running)
            {
                status.State = ExternalJobState.Cancelled;
                _jobs[externalJobId] = (status, DateTime.UtcNow);
                return Task.FromResult(true);
            }
        }
        return Task.FromResult(false);
    }
}
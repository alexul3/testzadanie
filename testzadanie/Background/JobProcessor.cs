using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Orchestrator.Models.Entities;
using Orchestrator.Repositories;
using Orchestrator.Services.Orchestration;
using Orchestrator.Services.SearchEngine;

namespace Orchestrator.Background;

public class JobProcessor : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<JobProcessor> _logger;

    public JobProcessor(IServiceProvider serviceProvider, ILogger<JobProcessor> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("JobProcessor started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var jobQueue = scope.ServiceProvider.GetRequiredService<IJobQueue>();
                var jobRepository = scope.ServiceProvider.GetRequiredService<IJobRepository>();
                var searchEngine = scope.ServiceProvider.GetRequiredService<ISearchEngineClient>();

                var jobTask = await jobQueue.DequeueAsync(stoppingToken);

                // Устанавливаем корреляционный ID для логирования в рамках этой задачи
                using (_logger.BeginScope(new Dictionary<string, object>
                {
                    ["CorrelationId"] = jobTask.CorrelationId,
                    ["JobId"] = jobTask.JobId
                }))
                {
                    _logger.LogInformation("Processing job {JobId} for source {SourceId}", jobTask.JobId, jobTask.SourceId);

                    var job = await jobRepository.GetJobAsync(jobTask.JobId);
                    if (job == null)
                    {
                        _logger.LogWarning("Job {JobId} not found, skipping.", jobTask.JobId);
                        continue;
                    }

                    if (job.Status == JobStatus.Cancelled)
                    {
                        _logger.LogInformation("Job {JobId} was cancelled before processing.", jobTask.JobId);
                        continue;
                    }

                    job.Status = JobStatus.Running;
                    job.StartedAt = DateTime.UtcNow;
                    await jobRepository.UpdateJobAsync(job);

                    try
                    {
                        // 1. Запускаем индексацию во внешнем сервисе
                        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30)); // таймаут на старт
                        var startResult = await searchEngine.StartIndexationAsync(jobTask.SourceId, jobTask.SourcePath, cts.Token);

                        if (!startResult.Accepted)
                        {
                            job.Status = JobStatus.Failed;
                            job.ErrorMessage = startResult.ErrorMessage ?? "External engine rejected";
                            job.CompletedAt = DateTime.UtcNow;
                            await jobRepository.UpdateJobAsync(job);
                            _logger.LogError("External engine rejected job {JobId}: {Error}", jobTask.JobId, job.ErrorMessage);
                            continue;
                        }

                        var externalJobId = startResult.ExternalJobId;
                        _logger.LogInformation("External job {ExternalJobId} started for internal job {JobId}", externalJobId, jobTask.JobId);

                        // 2. Мониторим статус
                        ExternalJobStatus externalStatus;
                        do
                        {
                            await Task.Delay(2000, stoppingToken); // пауза между опросами
                            externalStatus = await searchEngine.GetIndexationStatusAsync(externalJobId, stoppingToken);

                            // Обновляем детали задачи
                            job.Details ??= new JobDetails();
                            job.Details.TotalFiles = externalStatus.TotalFiles ?? job.Details.TotalFiles;
                            job.Details.ProcessedFiles = externalStatus.ProcessedFiles ?? job.Details.ProcessedFiles;
                            if (externalStatus.Errors != null)
                            {
                                job.Details.Errors = externalStatus.Errors
                                    .Select(e => new FileError { FilePath = e.FilePath, Error = e.Error })
                                    .ToList();
                            }

                            // Проверяем, не отменили ли задачу извне
                            var currentJob = await jobRepository.GetJobAsync(jobTask.JobId);
                            if (currentJob?.Status == JobStatus.Cancelled)
                            {
                                _logger.LogInformation("Job {JobId} was cancelled, requesting external cancellation", jobTask.JobId);
                                await searchEngine.CancelIndexationAsync(externalJobId, stoppingToken);
                                break;
                            }

                            await jobRepository.UpdateJobAsync(job);

                        } while (externalStatus.State == ExternalJobState.Pending || externalStatus.State == ExternalJobState.Running);

                        // 3. Финальный статус
                        switch (externalStatus.State)
                        {
                            case ExternalJobState.Completed:
                                job.Status = JobStatus.Completed;
                                break;
                            case ExternalJobState.PartiallyCompleted:
                                job.Status = JobStatus.PartiallyCompleted;
                                break;
                            case ExternalJobState.Failed:
                                job.Status = JobStatus.Failed;
                                job.ErrorMessage = externalStatus.ErrorMessage ?? "External job failed";
                                break;
                            case ExternalJobState.Cancelled:
                                job.Status = JobStatus.Cancelled;
                                break;
                            default:
                                job.Status = JobStatus.Failed;
                                job.ErrorMessage = "Unexpected external state";
                                break;
                        }

                        job.CompletedAt = DateTime.UtcNow;
                        await jobRepository.UpdateJobAsync(job);
                        _logger.LogInformation("Job {JobId} finished with status {Status}", jobTask.JobId, job.Status);
                    }
                    catch (OperationCanceledException)
                    {
                        job.Status = JobStatus.Failed;
                        job.ErrorMessage = "Timeout while communicating with external engine";
                        job.CompletedAt = DateTime.UtcNow;
                        await jobRepository.UpdateJobAsync(job);
                        _logger.LogError("Timeout processing job {JobId}", jobTask.JobId);
                    }
                    catch (Exception ex)
                    {
                        job.Status = JobStatus.Failed;
                        job.ErrorMessage = $"Internal error: {ex.Message}";
                        job.CompletedAt = DateTime.UtcNow;
                        await jobRepository.UpdateJobAsync(job);
                        _logger.LogError(ex, "Error processing job {JobId}", jobTask.JobId);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // Завершение работы
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Critical error in JobProcessor loop");
                await Task.Delay(5000, stoppingToken);
            }
        }

        _logger.LogInformation("JobProcessor stopped.");
    }
}
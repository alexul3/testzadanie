using Orchestrator.Background;
using Orchestrator.Repositories;
using Orchestrator.Services.Orchestration;
using Orchestrator.Services.SearchEngine;
using Orchestrator.Services.SearchEngine.Mock;
using Microsoft.AspNetCore.Builder;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Correlation
builder.Services.AddSingleton<ICorrelationContext, CorrelationContext>();
builder.Services.AddHttpContextAccessor();

// Repositories
builder.Services.AddSingleton<IJobRepository, InMemoryJobRepository>();

// Orchestration
builder.Services.AddSingleton<IJobQueue, InMemoryJobQueue>();
builder.Services.AddScoped<IJobOrchestrator, JobOrchestrator>();
builder.Services.AddHostedService<JobProcessor>();

// External search engine mock
builder.Services.AddSingleton<ISearchEngineClient, MockSearchEngineClient>();

// Logging
builder.Logging.ClearProviders();
builder.Logging.AddConsole();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
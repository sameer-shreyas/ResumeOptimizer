using System.Text.Json;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using ResumeOptim.API.DTOs;
using ResumeOptim.API.Models;

namespace ResumeOptim.API.Services;

public interface IAnalysisService
{
    // Retry only transient failures (network, AI 5xx/429, DB connectivity, malformed AI JSON),
    // with short delays so retries finish inside the frontend's 5-minute polling window.
    // Anything else — notably AnalysisFailedException — fails the job immediately.
    [AutomaticRetry(
        Attempts = 3,
        DelaysInSeconds = new[] { 10, 30, 60 },
        OnlyOn = new[]
        {
            typeof(HttpRequestException), typeof(TaskCanceledException), typeof(TimeoutException),
            typeof(IOException), typeof(NpgsqlException), typeof(DbUpdateException), typeof(JsonException)
        })]
    Task ProcessAnalysisAsync(FileProcessingData fileData);
    Task<AnalysisResponseDto?> GetReportAsync(Guid reportId);
    Task<List<AnalysisResponseDto>> GetSessionReportsAsync(string sessionId);
    Task<AnalysisReport> GetReportModelAsync(Guid reportId);
}
using Microsoft.AspNetCore.Mvc;
using ResumeOptim.API.DTOs;
using ResumeOptim.API.Services;
using ResumeOptim.API.Validators;
using FluentValidation;
using Hangfire;

namespace ResumeOptim.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AnalysisController : ControllerBase
{
    private readonly IAnalysisService _analysisService;
    private readonly IFileProcessingService _fileProcessingService;
    private readonly IValidator<AnalysisRequestDto> _validator;
    private readonly ILogger<AnalysisController> _logger;
    private readonly IPdfService _pdfService;

    public AnalysisController(
        IAnalysisService analysisService,
        IFileProcessingService fileProcessingService,
        IValidator<AnalysisRequestDto> validator,
        ILogger<AnalysisController> logger,
        IPdfService pdfService)
    {
        _analysisService = analysisService;
        _fileProcessingService = fileProcessingService;
        _validator = validator;
        _logger = logger;
        _pdfService = pdfService;
    }

    [HttpPost("upload")]
    public async Task<IActionResult> UploadAndAnalyze([FromForm] AnalysisRequestDto request)
    {
        try
        {
            // Collapse whitespace first, so limits apply to the text the AI actually receives
            request.JobDescription = JobDescriptionText.Normalize(request.JobDescription);

            // Validate request and file
            var validationResult = await _validator.ValidateAsync(request);
            if (!validationResult.IsValid)
            {
                return BadRequest(validationResult.Errors);
            }

            var fileValidation = await _fileProcessingService.ValidateFileAsync(request.ResumeFile);
            if (!fileValidation.IsValid)
            {
                return BadRequest(new { error = fileValidation.ErrorMessage });
            }

            // Generate session ID if not provided
            var sessionId = request.SessionId ?? Guid.NewGuid().ToString();

            // Prepare file data for background processing
            var fileData = new FileProcessingData
            {
                FileName = request.ResumeFile.FileName,
                ContentType = request.ResumeFile.ContentType,
                Content = await GetFileBytes(request.ResumeFile),
                SessionId = sessionId,
                JobDescription = request.JobDescription
            };

            // Queue background job with serializable data
            var jobId = BackgroundJob.Enqueue<IAnalysisService>(
                service => service.ProcessAnalysisAsync(fileData));

            _logger.LogInformation("Analysis job queued with ID: {JobId} for session: {SessionId}",
                jobId, sessionId);

            return Ok(new { jobId, sessionId, message = "Analysis started. Use the job ID to check status." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing analysis request");
            return StatusCode(500, new { error = "Internal server error occurred" });
        }
    }

    private async Task<byte[]> GetFileBytes(IFormFile file)
    {
        using (var memoryStream = new MemoryStream())
        {
            await file.CopyToAsync(memoryStream);
            return memoryStream.ToArray();
        }
    }
    [HttpGet("status/{jobId}")]
    public IActionResult GetJobStatus(string jobId)
    {
        try
        {
            using var connection = JobStorage.Current.GetConnection();
            var jobData = connection.GetJobData(jobId);
            if (jobData == null)
            {
                return NotFound(new { error = "Job not found" });
            }

            // Map Hangfire states to client-expected values
            string state = jobData.State?.ToLower();
            string clientState = state switch
            {
                "succeeded" => "succeeded",
                "failed" => "failed",
                "deleted" => "failed",    // Terminal state
                "expired" => "failed",    // Terminal state
                "processing" => "processing",
                "enqueued" => "enqueued",
                _ => "processing"         // Default for other states
            };

            // For failed jobs, surface a user-safe reason: our own AnalysisFailedException
            // messages are written for users; anything else gets a generic message.
            string? error = null;
            if (clientState == "failed")
            {
                error = "Analysis failed. Please try again.";
                var stateData = connection.GetStateData(jobId);
                if (stateData?.Data != null
                    && stateData.Data.TryGetValue("ExceptionType", out var exType)
                    && exType == typeof(AnalysisFailedException).FullName
                    && stateData.Data.TryGetValue("ExceptionMessage", out var exMessage)
                    && !string.IsNullOrWhiteSpace(exMessage))
                {
                    error = exMessage;
                }
            }

            return Ok(new
            {
                jobId,
                state = clientState,
                createdAt = jobData.CreatedAt,
                error
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting job status for ID: {JobId}", jobId);
            return StatusCode(500, new { error = "Error retrieving job status" });
        }
    }
    [HttpGet("report/{reportId:guid}")]
    public async Task<IActionResult> GetReport(Guid reportId)
    {
        try
        {
            var report = await _analysisService.GetReportAsync(reportId);
            
            if (report == null)
            {
                return NotFound(new { error = "Report not found" });
            }

            return Ok(report);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving report: {ReportId}", reportId);
            return StatusCode(500, new { error = "Error retrieving report" });
        }
    }

    [HttpGet("session/{sessionId}/reports")]
    public async Task<IActionResult> GetSessionReports(string sessionId)
    {
        try
        {
            var reports = await _analysisService.GetSessionReportsAsync(sessionId);
            return Ok(reports);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving session reports for: {SessionId}", sessionId);
            return StatusCode(500, new { error = "Error retrieving session reports" });
        }
    }

    [HttpGet("/health")]
    public IActionResult Health()
    {
        _logger.LogInformation("Health check hit at {Time}", DateTime.UtcNow);
        return Ok(new { status = "healthy" });
    }

    [HttpGet("report/{reportId:guid}/pdf")]
    public async Task<IActionResult> DownloadPdfReport(Guid reportId)
    {
        try
        {
            var report = await _analysisService.GetReportModelAsync(reportId);
            if (report == null)
            {
                return NotFound(new { error = "Report not found" });
            }

            var pdfBytes = _pdfService.GenerateReportPdf(report);

            var fileName = $"ResumeAnalysis_" +
                          $"{report.UploadedFile?.FileName?.Replace(" ", "_") ?? "report"}_" +
                          $"{DateTime.UtcNow:yyyyMMdd}.pdf";

            return File(pdfBytes, "application/pdf", fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "PDF generation failed for report: {ReportId}", reportId);
            return StatusCode(500, new { error = "PDF generation failed" });
        }
    }
}
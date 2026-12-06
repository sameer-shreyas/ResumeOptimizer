using Microsoft.EntityFrameworkCore;
using ResumeOptim.API.Data;
using ResumeOptim.API.DTOs;
using ResumeOptim.API.Models;
using System.Text.Json;

namespace ResumeOptim.API.Services;

public class AnalysisService : IAnalysisService
{
    private readonly ApplicationDbContext _context;
    private readonly IFileProcessingService _fileProcessingService;
    private readonly IBlobStorageService _blobStorageService;
    private readonly IAIAnalysisClient _aiAnalysisClient;
    private readonly ICacheService _cacheService;
    private readonly ILogger<AnalysisService> _logger;

    public AnalysisService(
        ApplicationDbContext context,
        IFileProcessingService fileProcessingService,
        IBlobStorageService blobStorageService,
        IAIAnalysisClient aiAnalysisClient,
        ICacheService cacheService,
        ILogger<AnalysisService> logger)
    {
        _context = context;
        _fileProcessingService = fileProcessingService;
        _blobStorageService = blobStorageService;
        _aiAnalysisClient = aiAnalysisClient;
        _cacheService = cacheService;
        _logger = logger;
    }

    public async Task ProcessAnalysisAsync(FileProcessingData fileData)
    {
        try
        {
            _logger.LogInformation("Starting analysis for session: {SessionId}", fileData.SessionId);

            // Wrap the bytes as an IFormFile. Each consumer gets its own stream, since the
            // PDF/DOCX parsers may dispose or move the stream they read.
            FormFile CreateFormFile(Stream stream) =>
                new(stream, 0, stream.Length, fileData.FileName, fileData.FileName)
                {
                    Headers = new HeaderDictionary(),
                    ContentType = fileData.ContentType
                };

            // 1. Extract text from file (no side effects, so safe to repeat on retry)
            string resumeText;
            try
            {
                using var extractStream = new MemoryStream(fileData.Content);
                resumeText = await _fileProcessingService.ProcessFileAsync(CreateFormFile(extractStream));
            }
            catch (InvalidOperationException ex)
            {
                throw new AnalysisFailedException(
                    "We couldn't read text from your resume. Please upload a text-based PDF or DOCX file.", ex);
            }

            // 2. Check cache for similar job descriptions
            var cacheKey = GenerateJobDescriptionCacheKey(fileData.JobDescription);
            var cachedKeywords = await _cacheService.GetAsync<List<string>>(cacheKey);

            // 3. Call AI analysis service
            var aiRequest = new AIAnalysisRequest
            {
                ResumeText = resumeText,
                JobDescription = fileData.JobDescription,
                AnalysisType = "full"
            };

            // Identical resume + job description always return the identical result (and skip the AI call)
            var resultKey = GenerateResultCacheKey(resumeText, fileData.JobDescription);
            var aiResponse = await _cacheService.GetAsync<AIAnalysisResponse>(resultKey);
            if (aiResponse == null)
            {
                aiResponse = await _aiAnalysisClient.AnalyzeWithCerebras(aiRequest);
                await _cacheService.SetAsync(resultKey, aiResponse, TimeSpan.FromDays(7));
            }

            // 4. Cache job description keywords if not cached
            if (cachedKeywords == null && aiResponse.KeywordMatches.Any())
            {
                await _cacheService.SetAsync(cacheKey, aiResponse.KeywordMatches, TimeSpan.FromHours(24));
            }

            // 5. Only now that analysis succeeded, store the file — so failed/retried jobs
            //    don't leave duplicate blobs and UploadedFiles rows behind
            using var uploadStream = new MemoryStream(fileData.Content);
            var formFile = CreateFormFile(uploadStream);
            var blobPath = await _blobStorageService.UploadFileAsync(formFile, fileData.SessionId);

            var uploadedFile = new UploadedFile
            {
                Id = Guid.NewGuid(),
                FileName = formFile.FileName,
                BlobPath = blobPath,
                ContentType = formFile.ContentType,
                FileSize = formFile.Length,
                SessionId = fileData.SessionId
            };
            _context.UploadedFiles.Add(uploadedFile);

            // 6. Save analysis results (same SaveChanges as the file record)
            var analysisReport = new AnalysisReport
            {
                Id = Guid.NewGuid(),
                Score = aiResponse.Score,
                JobDescription = fileData.JobDescription,
                FileId = uploadedFile.Id,
                CreatedAt = DateTime.UtcNow,
            };

            analysisReport.SetSuggestions(aiResponse.Suggestions);
            analysisReport.SetKeywordMatches(aiResponse.KeywordMatches);
            analysisReport.SetMissingKeywords(aiResponse.MissingKeywords);

            _context.AnalysisReports.Add(analysisReport);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Analysis completed for session: {SessionId}, Report ID: {ReportId}",
                fileData.SessionId, analysisReport.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing analysis for session: {SessionId}",
                fileData.SessionId);
            throw;
        }
    }
    public async Task<AnalysisResponseDto?> GetReportAsync(Guid reportId)
    {
        var report = await _context.AnalysisReports
            .Include(r => r.UploadedFile)
            .FirstOrDefaultAsync(r => r.Id == reportId);

        if (report == null)
        {
            return null;
        }

        return new AnalysisResponseDto
        {
            ReportId = report.Id,
            Score = report.Score,
            Suggestions = JsonSerializer.Deserialize<List<SuggestionDto>>(report.Suggestions) ?? new(),
            KeywordMatches = JsonSerializer.Deserialize<List<string>>(report.KeywordMatches) ?? new(),
            MissingKeywords = JsonSerializer.Deserialize<List<string>>(report.MissingKeywords) ?? new(),
            FileName = report.UploadedFile.FileName,
            CreatedAt = report.CreatedAt
        };
    }
    public async Task<AnalysisReport> GetReportModelAsync(Guid reportId)
    {
        return await _context.AnalysisReports
            .Include(r => r.UploadedFile)
            .FirstOrDefaultAsync(r => r.Id == reportId);
    }

    public async Task<List<AnalysisResponseDto>> GetSessionReportsAsync(string sessionId)
    {
        var reports = await _context.AnalysisReports
            .Include(r => r.UploadedFile)
            .Where(r => r.UploadedFile.SessionId == sessionId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        return reports.Select(report => new AnalysisResponseDto
        {
            ReportId = report.Id,
            Score = report.Score,
            Suggestions = JsonSerializer.Deserialize<List<SuggestionDto>>(report.Suggestions) ?? new(),
            KeywordMatches = JsonSerializer.Deserialize<List<string>>(report.KeywordMatches) ?? new(),
            MissingKeywords = JsonSerializer.Deserialize<List<string>>(report.MissingKeywords) ?? new(),
            FileName = report.UploadedFile.FileName,
            CreatedAt = report.CreatedAt
        }).ToList();
    }

    // v2 = prompt/scoring version; bump it to invalidate cached results when the scoring changes
    private static string GenerateResultCacheKey(string resumeText, string jobDescription)
    {
        static string Norm(string t) => string.Join(' ', t.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        var bytes = System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(Norm(resumeText) + "\n---\n" + Norm(jobDescription)));
        return $"analysis_v2_{Convert.ToHexString(bytes)}";
    }

    private string GenerateJobDescriptionCacheKey(string jobDescription)
    {
        var hash = jobDescription.GetHashCode();
        return $"job_keywords_{Math.Abs(hash)}";
    }
}
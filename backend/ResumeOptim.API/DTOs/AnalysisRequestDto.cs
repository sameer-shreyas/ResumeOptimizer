using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ResumeOptim.API.DTOs;

public class AnalysisRequestDto
{
    [Required]
    public IFormFile ResumeFile { get; set; } = null!;
    
    [Required]
    // Raw ceiling only; the real min/max is checked on the normalized text in AnalysisRequestValidator
    [StringLength(ResumeOptim.API.Validators.JobDescriptionText.MaxRawLength)]
    public string JobDescription { get; set; } = string.Empty;
    
    public string? SessionId { get; set; }
}

public class AnalysisResponseDto
{
    public Guid ReportId { get; set; }
    public int Score { get; set; }
    public List<SuggestionDto> Suggestions { get; set; } = new();
    public List<string> KeywordMatches { get; set; } = new();
    public List<string> MissingKeywords { get; set; } = new();
    public string FileName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class SuggestionDto
{
    public string Id { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? Example { get; set; }
    public string Impact { get; set; } = string.Empty;
}

public class AIAnalysisRequest
{
    [JsonPropertyName("resume_text")]
    public string ResumeText { get; set; }

    [JsonPropertyName("job_description")]
    public string JobDescription { get; set; }

    [JsonPropertyName("analysis_type")]
    public string AnalysisType { get; set; }
}

public class AIAnalysisResponse
{
    public int Score { get; set; }
    public List<RequirementAssessment> Requirements { get; set; } = new();
    public List<SuggestionDto> Suggestions { get; set; } = new();
    public List<string> KeywordMatches { get; set; } = new();
    public List<string> MissingKeywords { get; set; } = new();
    public Dictionary<string, object> Metadata { get; set; } = new();
}

// One requirement from the job description and how well the resume covers it.
// The AI only classifies; the score itself is computed in code (see ScoreCalculator) so it is repeatable.
public class RequirementAssessment
{
    public string Term { get; set; } = string.Empty;
    // skill | experience | qualification | keyword
    public string Category { get; set; } = string.Empty;
    // match | partial | missing
    public string Status { get; set; } = string.Empty;
    // Abbreviations / spelling variants of Term (e.g. "k8s" for "Kubernetes"), used for the literal check in code
    public List<string> Aliases { get; set; } = new();
}

public class CerebrasRequest
{
    [JsonPropertyName("model")]
    public string Model { get; set; } = "llama3.1-70b";

    [JsonPropertyName("messages")]
    public List<ChatMessage> Messages { get; set; } = new();

    [JsonPropertyName("max_tokens")]
    public int MaxTokens { get; set; } = 4000;

    [JsonPropertyName("temperature")]
    public float Temperature { get; set; } = 0.3f;

    [JsonPropertyName("seed")]
    public int Seed { get; set; } = 42;

    [JsonPropertyName("response_format")]
    public ResponseFormat Format { get; set; } = new();
}

public class ResponseFormat
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "json_object";
}

public class ChatMessage
{
    [JsonPropertyName("role")]
    public string Role { get; set; }

    [JsonPropertyName("content")]
    public string Content { get; set; }
}

public class CerebrasResponse
{
    [JsonPropertyName("choices")]
    public List<Choice> Choices { get; set; }
}

public class Choice
{
    [JsonPropertyName("message")]
    public Message Message { get; set; }
}

public class Message
{
    [JsonPropertyName("content")]
    public string Content { get; set; } // Contains JSON string
}
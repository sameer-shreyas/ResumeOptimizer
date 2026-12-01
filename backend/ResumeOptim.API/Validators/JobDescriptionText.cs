using System.Text.RegularExpressions;

namespace ResumeOptim.API.Validators;

/// <summary>
/// Job description length limits and normalization. Keep in sync with
/// src/utils/jobDescription.ts on the frontend.
/// </summary>
public static partial class JobDescriptionText
{
    public const int MinLength = 50;

    // Bounded by the AI provider's per-request token budget (Groq free tier: 8K tokens/min).
    // ~720 tokens system prompt + ~2.5K output + resume (~2-3K) leaves ~2.5K tokens ≈ 10K chars.
    public const int MaxLength = 10_000;

    // Hard ceiling on the raw form field, before whitespace is collapsed (abuse guard only).
    public const int MaxRawLength = 30_000;

    /// <summary>
    /// Collapses whitespace so pasted job posts (blank lines, indentation) don't waste the
    /// character limit or AI tokens: blank-line runs become one newline, space/tab runs one space.
    /// </summary>
    public static string Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;
        var collapsed = HorizontalWhitespace().Replace(text, " ");
        collapsed = NewlineRuns().Replace(collapsed, "\n");
        return collapsed.Trim();
    }

    [GeneratedRegex(@"[ \t\f\v ]+")]
    private static partial Regex HorizontalWhitespace();

    [GeneratedRegex(@"\s*[\r\n]\s*")]
    private static partial Regex NewlineRuns();
}

using System.Text.RegularExpressions;
using ResumeOptim.API.DTOs;

namespace ResumeOptim.API.Services;

/// <summary>
/// Checks the AI's skill/keyword verdicts against the resume text in code, so explicit matches
/// no longer depend on the model's mood: a term that is literally in the resume is always a match,
/// and a "match" the AI cannot back up with text is downgraded to "partial".
/// </summary>
public static class RequirementVerifier
{
    private static readonly HashSet<string> Checked = new() { "skill", "keyword" };

    public static void Apply(AIAnalysisResponse response, string resumeText)
    {
        if (response.Requirements.Count == 0 || string.IsNullOrWhiteSpace(resumeText)) return;

        var text = resumeText.ToLowerInvariant();
        var squashed = Squash(text);

        foreach (var req in response.Requirements)
        {
            if (!Checked.Contains((req.Category ?? "").Trim().ToLowerInvariant())) continue;

            var found = new[] { req.Term }.Concat(req.Aliases ?? new())
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .Any(t => Contains(text, squashed, t.Trim().ToLowerInvariant()));

            var status = (req.Status ?? "").Trim().ToLowerInvariant();
            if (found) req.Status = "match";
            else if (status == "match") req.Status = "partial"; // semantic match without literal evidence
        }

        // Keep the keyword chips consistent with the score
        var listed = response.Requirements
            .Where(r => Checked.Contains((r.Category ?? "").Trim().ToLowerInvariant()))
            .ToList();
        if (listed.Count > 0)
        {
            response.KeywordMatches = listed.Where(r => r.Status == "match").Select(r => r.Term).Distinct().ToList();
            response.MissingKeywords = listed.Where(r => r.Status != "match").Select(r => r.Term).Distinct().ToList();
        }
    }

    // Whole-word match, plus a separator-insensitive match ("node.js" = "nodejs" = "node js") for terms of 4+ chars
    private static bool Contains(string text, string squashedText, string term)
    {
        if (Regex.IsMatch(text, $@"(?<![a-z0-9]){Regex.Escape(term)}(?![a-z0-9])")) return true;
        var s = Squash(term);
        return s.Length >= 4 && squashedText.Contains(s);
    }

    private static string Squash(string t) => Regex.Replace(t, @"[\s.\-_/]", "");
}

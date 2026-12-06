using ResumeOptim.API.DTOs;

namespace ResumeOptim.API.Services;

/// <summary>
/// Turns the AI's requirement classification into a 0-100 score using fixed weights,
/// so identical classifications always produce identical scores.
/// </summary>
public static class ScoreCalculator
{
    private static readonly Dictionary<string, double> Weights = new()
    {
        ["skill"] = 40,
        ["experience"] = 30,
        ["qualification"] = 20,
        ["keyword"] = 10,
    };

    public static int? Calculate(IEnumerable<RequirementAssessment>? requirements)
    {
        if (requirements == null) return null;

        double earned = 0, available = 0;
        foreach (var group in requirements
                     .Where(r => !string.IsNullOrWhiteSpace(r.Term))
                     .GroupBy(r => Weights.ContainsKey(r.Category?.Trim().ToLowerInvariant() ?? "")
                         ? r.Category.Trim().ToLowerInvariant() : "keyword"))
        {
            var items = group.ToList();
            var points = items.Sum(r => (r.Status ?? "").Trim().ToLowerInvariant() switch
            {
                "match" => 1.0,
                "partial" => 0.5,
                _ => 0.0,
            });
            // Categories the JD doesn't mention are skipped, so their weight is shared by the rest
            available += Weights[group.Key];
            earned += Weights[group.Key] * points / items.Count;
        }

        return available == 0 ? null : (int)Math.Round(earned / available * 100);
    }
}

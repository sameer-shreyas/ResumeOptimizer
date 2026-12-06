using System.Text.Json;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using ResumeOptim.API.DTOs;
using ResumeOptim.API.Models;

namespace ResumeOptim.API.Services
{
    /// <summary>
    /// Builds the downloadable "match report" PDF. Styled to match the web app's "Red Pen" theme:
    /// white paper, navy ink, serif headings, and red marks for anything that needs fixing.
    /// </summary>
    public class PdfService : IPdfService
    {
        // Red Pen palette (keep in sync with tailwind.config.js)
        private const string Ink = "#14213D";
        private const string Muted = "#58627A";
        private const string Faint = "#8A93A6";
        private const string Line = "#E6E8EE";
        private const string Paper = "#F7F8FB";
        private const string Red = "#C0262D";
        private const string RedSoft = "#FDEAEA";
        private const string RedMid = "#DD7B80";
        private const string Green = "#1E7A55";
        private const string GreenSoft = "#EAF4EF";

        private const string Serif = "Source Serif 4";

        static PdfService()
        {
            RegisterEmbeddedFont("SourceSerif4-Semibold.ttf");
            RegisterEmbeddedFont("SourceSerif4-It.ttf");
        }

        // If a font is missing, QuestPDF silently falls back to its default (Lato), so the PDF still renders
        private static void RegisterEmbeddedFont(string fileName)
        {
            var assembly = typeof(PdfService).Assembly;
            var resource = assembly.GetManifestResourceNames()
                .FirstOrDefault(n => n.EndsWith(fileName, StringComparison.OrdinalIgnoreCase));
            if (resource == null) return;

            using var source = assembly.GetManifestResourceStream(resource)!;
            var copy = new MemoryStream();
            source.CopyTo(copy);
            copy.Position = 0;
            FontManager.RegisterFont(copy);
        }

        public byte[] GenerateReportPdf(AnalysisReport report) => BuildDocument(report).GeneratePdf();

        public IDocument BuildDocument(AnalysisReport report)
        {
            var suggestions = Deserialize<List<SuggestionDto>>(report.Suggestions);
            var matched = Deserialize<List<string>>(report.KeywordMatches);
            var missing = Deserialize<List<string>>(report.MissingKeywords);
            var score = Math.Clamp(report.Score, 0, 100);
            var fileName = report.UploadedFile?.FileName ?? "Resume";
            var date = report.CreatedAt.ToString("d MMMM yyyy");

            return Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.MarginHorizontal(2, Unit.Centimetre);
                    page.MarginVertical(1.6f, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(10).FontColor(Ink).LineHeight(1.35f));

                    page.Header().PaddingBottom(14).Column(header =>
                    {
                        header.Item().Row(row =>
                        {
                            row.ConstantItem(20).Height(20).Background(Ink).AlignCenter().AlignMiddle()
                                .Text("R").FontFamily(Serif).SemiBold().FontSize(11).FontColor(Colors.White);
                            row.RelativeItem().PaddingLeft(8).AlignMiddle()
                                .Text("ResumeOptim.AI").SemiBold().FontSize(10.5f);
                            row.AutoItem().AlignMiddle().Text(date).FontSize(9).FontColor(Faint);
                        });
                        header.Item().PaddingTop(10).LineHorizontal(0.75f).LineColor(Line);
                    });

                    page.Content().Column(content =>
                    {
                        content.Spacing(20);

                        // Title
                        content.Item().Column(title =>
                        {
                            title.Item().Text("Resume match report")
                                .FontFamily(Serif).SemiBold().FontSize(27).LineHeight(1.1f);
                            title.Item().PaddingTop(4).Text(fileName).FontSize(10.5f).FontColor(Muted);
                        });

                        // Score
                        content.Item().Background(Paper).BorderTop(3).BorderColor(Ink).Padding(18).Row(row =>
                        {
                            row.ConstantItem(118).Column(s =>
                            {
                                s.Item().Text(score.ToString())
                                    .FontFamily(Serif).SemiBold().FontSize(58).LineHeight(1f)
                                    .FontColor(score >= 40 ? Ink : Red);
                                s.Item().PaddingTop(2).Text("out of 100").FontSize(9.5f).FontColor(Muted);
                            });

                            row.RelativeItem().PaddingLeft(10).Column(v =>
                            {
                                var (label, note) = Verdict(score);
                                v.Item().Text(label).FontFamily(Serif).SemiBold().FontSize(19);
                                v.Item().PaddingTop(3).Text(note).FontColor(Muted).FontSize(10.5f);

                                v.Item().PaddingTop(12).Height(6).Row(bar =>
                                {
                                    if (score > 0) bar.RelativeItem(score).Background(score >= 40 ? Ink : Red);
                                    if (score < 100) bar.RelativeItem(100 - score).Background(Line);
                                });

                                var total = matched.Count + missing.Count;
                                if (total > 0)
                                {
                                    v.Item().PaddingTop(10).Text(t =>
                                    {
                                        t.Span("Matches ").FontColor(Muted);
                                        t.Span($"{matched.Count} of {total}").SemiBold();
                                        t.Span(" keywords from the job post.").FontColor(Muted);
                                    });
                                }
                            });
                        });

                        // What to fix
                        content.Item().Column(fix =>
                        {
                            // Heading travels with the first suggestion so it is never stranded at a page bottom
                            fix.Item().ShowEntire().Column(first =>
                            {
                                first.Item().Element(c => SectionHeading(c, "What to fix",
                                    "Ordered by how much each change can raise your score."));

                                if (suggestions.Count == 0)
                                {
                                    first.Item().PaddingTop(10).Text("No changes needed. This resume already lines up with the job post.")
                                        .FontColor(Muted);
                                }
                                else
                                {
                                    first.Item().PaddingTop(13).Element(c => SuggestionBlock(c, suggestions[0]));
                                }
                            });

                            foreach (var suggestion in suggestions.Skip(1))
                            {
                                fix.Item().PaddingTop(13).ShowEntire().Element(c => SuggestionBlock(c, suggestion));
                            }
                        });

                        // Keywords: kept together on one page (heading + both lists)
                        content.Item().ShowEntire().Column(kw =>
                        {
                            kw.Item().Element(c => SectionHeading(c, "Keywords", null));
                            kw.Item().PaddingTop(12).Element(c => KeywordGroup(c, "Missing from your resume", missing, isMissing: true));
                            kw.Item().PaddingTop(14).Element(c => KeywordGroup(c, "Already in your resume", matched, isMissing: false));
                        });

                        // Job description (reference)
                        if (!string.IsNullOrWhiteSpace(report.JobDescription))
                        {
                            content.Item().Column(jd =>
                            {
                                jd.Item().Element(c => SectionHeading(c, "Job post compared against", null));
                                jd.Item().PaddingTop(8).Text(report.JobDescription.Trim())
                                    .FontSize(9).FontColor(Muted).LineHeight(1.45f);
                            });
                        }
                    });

                    page.Footer().PaddingTop(10).Column(footer =>
                    {
                        footer.Item().LineHorizontal(0.75f).LineColor(Line);
                        footer.Item().PaddingTop(6).Row(row =>
                        {
                            row.RelativeItem().Text("ResumeOptim.AI").FontSize(8).FontColor(Faint);
                            row.AutoItem().Text(x =>
                            {
                                x.DefaultTextStyle(s => s.FontSize(8).FontColor(Faint));
                                x.Span("Page ");
                                x.CurrentPageNumber();
                                x.Span(" of ");
                                x.TotalPages();
                            });
                        });
                    });
                });
            });
        }

        private static void SectionHeading(IContainer container, string title, string? subtitle)
        {
            container.Column(c =>
            {
                c.Item().Text(title).FontFamily(Serif).SemiBold().FontSize(16);
                if (subtitle != null)
                    c.Item().PaddingTop(2).Text(subtitle).FontSize(9.5f).FontColor(Muted);
                c.Item().PaddingTop(6).LineHorizontal(0.75f).LineColor(Line);
            });
        }

        private static void SuggestionBlock(IContainer container, SuggestionDto s)
        {
            var severity = GetSeverity(s);
            var dot = severity switch { Severity.High => Red, Severity.Medium => RedMid, _ => Faint };
            var noteColor = severity switch { Severity.High => Red, Severity.Medium => RedMid, _ => Muted };
            var note = ImpactNote(s, severity);

            container.Row(row =>
            {
                row.ConstantItem(14).PaddingTop(4).Column(d =>
                    d.Item().Width(6).Height(6).Background(dot));

                row.RelativeItem().Column(col =>
                {
                    col.Item().Row(title =>
                    {
                        title.RelativeItem().Text(s.Title).SemiBold().FontSize(11);
                        if (!string.IsNullOrWhiteSpace(note))
                        {
                            title.AutoItem().PaddingLeft(10).Text(note)
                                .FontFamily(Serif).Italic().FontSize(10).FontColor(noteColor);
                        }
                    });

                    if (!string.IsNullOrWhiteSpace(s.Description))
                        col.Item().PaddingTop(3).Text(s.Description).FontColor(Muted);

                    if (!string.IsNullOrWhiteSpace(s.Example))
                    {
                        col.Item().PaddingTop(7).BorderLeft(2).BorderColor(Red).Background(Paper)
                            .PaddingVertical(7).PaddingHorizontal(10)
                            .Text(s.Example).FontFamily(Serif).Italic().FontSize(10.5f).LineHeight(1.4f);
                    }
                });
            });
        }

        private static void KeywordGroup(IContainer container, string label, List<string> words, bool isMissing)
        {
            container.Column(col =>
            {
                col.Item().Text(t =>
                {
                    t.Span(label).SemiBold().FontSize(10.5f);
                    t.Span($"   {words.Count}").FontColor(Faint).FontSize(10);
                });

                if (words.Count == 0)
                {
                    col.Item().PaddingTop(5).Text(isMissing
                        ? "None. You cover every keyword we found."
                        : "None of the job's keywords were found.").FontColor(Muted);
                    return;
                }

                col.Item().PaddingTop(5).Text(t =>
                {
                    t.DefaultTextStyle(s => s.LineHeight(1.9f));
                    for (var i = 0; i < words.Count; i++)
                    {
                        var span = t.Span($" {words[i]} ");
                        if (isMissing)
                            // Proofreader's mark: red text with a wavy underline
                            span.FontColor(Red).BackgroundColor(RedSoft).Underline().DecorationWavy().DecorationColor(Red);
                        else
                            span.FontColor(Green).BackgroundColor(GreenSoft);

                        if (i < words.Count - 1) t.Span("  ");
                    }
                });
            });
        }

        private enum Severity { High, Medium, Low }

        // The AI returns Type as Critical|Moderate|Minor; older data may use high/medium/low or critical/warning/improvement
        private static Severity GetSeverity(SuggestionDto s)
        {
            var type = (s.Type ?? string.Empty).Trim().ToLowerInvariant();
            var impact = (s.Impact ?? string.Empty).Trim().ToLowerInvariant();

            if (type is "critical" || impact is "high") return Severity.High;
            if (type is "moderate" or "warning" || impact is "medium") return Severity.Medium;
            return Severity.Low;
        }

        // Shown as a red-pen margin note: the AI's own text ("+8 points if fixed") when given, else a plain label
        private static string ImpactNote(SuggestionDto s, Severity severity)
        {
            var impact = (s.Impact ?? string.Empty).Trim();
            return impact.ToLowerInvariant() switch
            {
                "high" => "High impact",
                "medium" => "Medium impact",
                "low" => "Low impact",
                "" => severity switch { Severity.High => "High impact", Severity.Medium => "Medium impact", _ => "Low impact" },
                _ => impact
            };
        }

        private static (string Label, string Note) Verdict(int score) => score switch
        {
            >= 80 => ("Strong match", "Your resume covers most of what this job asks for."),
            >= 60 => ("Good match", "A few targeted changes would make this resume stand out."),
            >= 40 => ("Partial match", "Several requirements are missing or hard to find. Start with the fixes below."),
            _ => ("Weak match", "This resume misses many of the job's requirements. The fixes below show where to start.")
        };

        private static T Deserialize<T>(string json) where T : new()
        {
            if (string.IsNullOrWhiteSpace(json))
                return new T();

            try
            {
                return JsonSerializer.Deserialize<T>(json) ?? new T();
            }
            catch
            {
                return new T();
            }
        }
    }
}

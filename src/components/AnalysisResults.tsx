import React, { useState } from 'react';
import { ChevronDown, Download, Loader2 } from 'lucide-react';
import CircularProgress from './CircularProgress';

// The AI returns `type` as Critical|Moderate|Minor and `impact` as free text like "+8 points if fixed";
// older reports use critical/warning/improvement and high/medium/low. `id` can be empty.
interface Suggestion {
  id: string;
  type: string;
  title: string;
  description: string;
  example?: string;
  impact: string;
}

type Severity = 'high' | 'medium' | 'low';

const getSeverity = (s: Suggestion): Severity => {
  const type = (s.type ?? '').trim().toLowerCase();
  const impact = (s.impact ?? '').trim().toLowerCase();
  if (type === 'critical' || impact === 'high') return 'high';
  if (type === 'moderate' || type === 'warning' || impact === 'medium') return 'medium';
  return 'low';
};

// Show the AI's own wording ("+8 points if fixed") when given, otherwise a plain label
const getImpactNote = (s: Suggestion, severity: Severity): string => {
  const impact = (s.impact ?? '').trim();
  const labels: Record<Severity, string> = { high: 'High impact', medium: 'Medium impact', low: 'Low impact' };
  if (!impact || ['high', 'medium', 'low'].includes(impact.toLowerCase())) return labels[severity];
  return impact;
};

interface AnalysisResultsProps {
  score: number;
  suggestions: Suggestion[];
  keywordMatches: string[];
  missingKeywords: string[];
  fileName: string;
  isSaving?: boolean;
  onSaveReport: () => void;
  onNewCheck: () => void;
}

const verdict = (score: number) => {
  if (score >= 80) return { label: 'Strong match', note: 'Your resume covers most of what this job asks for.' };
  if (score >= 60) return { label: 'Good match', note: 'A few targeted changes would make this resume stand out.' };
  if (score >= 40) return { label: 'Partial match', note: 'Several requirements are missing or hard to find. Start with the fixes below.' };
  return { label: 'Weak match', note: 'This resume misses many of the job\'s requirements. The fixes below show where to start.' };
};

// Impact is written like a margin note in red pen; strength fades with impact
const impactStyle: Record<Severity, { dot: string; text: string }> = {
  high: { dot: 'bg-bad', text: 'text-bad' },
  medium: { dot: 'bg-bad/60', text: 'text-bad/80' },
  low: { dot: 'bg-ink-faint', text: 'text-ink-muted' },
};

const KeywordList: React.FC<{ title: string; words: string[]; tone: 'match' | 'missing'; empty: string }> = ({
  title,
  words,
  tone,
  empty,
}) => (
  <div>
    <h3 className="flex items-baseline justify-between text-sm font-semibold text-ink">
      {title}
      <span className="font-normal tabular-nums text-ink-faint">{words.length}</span>
    </h3>
    {words.length === 0 ? (
      <p className="mt-2 text-sm text-ink-faint">{empty}</p>
    ) : (
      <ul className="mt-3 flex flex-wrap gap-2">
        {words.map((word, i) => (
          <li
            key={`${word}-${i}`}
            className={`rounded-lg px-2.5 py-1 text-sm ${
              tone === 'match'
                ? 'bg-good-soft text-good'
                : // proofreader's mark: wavy red underline
                  'bg-bad-soft text-bad underline decoration-bad decoration-wavy underline-offset-[3px]'
            }`}
          >
            {word}
          </li>
        ))}
      </ul>
    )}
  </div>
);

const AnalysisResults: React.FC<AnalysisResultsProps> = ({
  score,
  suggestions,
  keywordMatches,
  missingKeywords,
  fileName,
  isSaving,
  onSaveReport,
  onNewCheck,
}) => {
  const [expanded, setExpanded] = useState<string[]>([]);
  const toggle = (id: string) =>
    setExpanded((prev) => (prev.includes(id) ? prev.filter((x) => x !== id) : [...prev, id]));

  const { label, note } = verdict(score);
  const totalKeywords = keywordMatches.length + missingKeywords.length;

  return (
    <div className="space-y-6">
      {/* Score */}
      <section className="rounded-xl border border-line bg-white p-6 shadow-panel sm:p-10">
        <div className="flex flex-col items-center gap-8 sm:flex-row sm:items-center sm:gap-12">
          <CircularProgress percentage={score} />
          <div className="min-w-0 text-center sm:text-left">
            <h2 className="font-serif text-3xl font-semibold text-ink">{label}</h2>
            <p className="mt-3 max-w-md text-ink-muted">{note}</p>
            {totalKeywords > 0 && (
              <p className="mt-4 text-ink-muted">
                Matches <strong className="font-semibold text-ink">{keywordMatches.length} of {totalKeywords}</strong>{' '}
                keywords from the job post.
              </p>
            )}
            <p className="mt-4 truncate text-sm text-ink-faint" title={fileName}>
              {fileName}
            </p>
          </div>
        </div>
      </section>

      <div className="flex flex-wrap items-center justify-between gap-3">
        <button
          type="button"
          onClick={onNewCheck}
          className="rounded px-1 py-2 font-semibold text-ink underline decoration-line decoration-2 underline-offset-4 hover:decoration-ink"
        >
          Check another resume
        </button>
        <button
          type="button"
          onClick={onSaveReport}
          disabled={isSaving}
          className="inline-flex items-center gap-2 rounded-lg border border-line bg-white px-4 py-2.5 font-semibold text-ink hover:border-ink-faint disabled:opacity-60"
        >
          {isSaving ? (
            <>
              <Loader2 className="h-4 w-4 animate-spin" aria-hidden="true" />
              Preparing PDF
            </>
          ) : (
            <>
              <Download className="h-4 w-4" aria-hidden="true" />
              Download PDF report
            </>
          )}
        </button>
      </div>

      <div className="grid gap-6 lg:grid-cols-3 lg:items-start">
        {/* Fixes */}
        <section className="rounded-xl border border-line bg-white p-6 sm:p-8 lg:col-span-2">
          <h2 className="font-serif text-xl font-semibold text-ink">What to fix</h2>
          <p className="mt-1 text-sm text-ink-muted">Ordered by how much each change can raise your score.</p>

          {suggestions.length === 0 ? (
            <p className="mt-6 text-ink-muted">No changes needed. This resume already lines up with the job post.</p>
          ) : (
            <ul className="mt-5 divide-y divide-line">
              {suggestions.map((s, index) => {
                const key = s.id || `suggestion-${index}`; // ids can be empty, so fall back to position
                const isOpen = expanded.includes(key);
                const severity = getSeverity(s);
                const style = impactStyle[severity];
                return (
                  <li key={key} className="py-4 first:pt-0 last:pb-0">
                    <div className="flex items-start gap-3">
                      <span className={`mt-2 h-2 w-2 shrink-0 rounded-full ${style.dot}`} aria-hidden="true" />
                      <div className="min-w-0 flex-1">
                        <div className="flex flex-wrap items-baseline justify-between gap-x-3 gap-y-1">
                          <h3 className="font-semibold text-ink">{s.title}</h3>
                          <span className={`font-serif text-sm italic ${style.text}`}>{getImpactNote(s, severity)}</span>
                        </div>
                        <p className="mt-1 text-[15px] leading-relaxed text-ink-muted">{s.description}</p>
                        {s.example && (
                          <>
                            <button
                              type="button"
                              onClick={() => toggle(key)}
                              aria-expanded={isOpen}
                              className="mt-2 inline-flex items-center gap-1 rounded text-sm font-semibold text-accent hover:text-accent-dark"
                            >
                              {isOpen ? 'Hide example' : 'Show example'}
                              <ChevronDown
                                className={`h-4 w-4 transition-transform ${isOpen ? 'rotate-180' : ''}`}
                                aria-hidden="true"
                              />
                            </button>
                            {isOpen && (
                              <p className="mt-2 border-l-2 border-bad bg-paper px-4 py-3 font-serif text-[15px] italic leading-relaxed text-ink">
                                {s.example}
                              </p>
                            )}
                          </>
                        )}
                      </div>
                    </div>
                  </li>
                );
              })}
            </ul>
          )}
        </section>

        {/* Keywords */}
        <section className="space-y-6 rounded-xl border border-line bg-white p-6 sm:p-8">
          <h2 className="font-serif text-xl font-semibold text-ink">Keywords</h2>
          <KeywordList
            title="Missing from your resume"
            words={missingKeywords}
            tone="missing"
            empty="None. You cover every keyword we found."
          />
          <KeywordList
            title="Already in your resume"
            words={keywordMatches}
            tone="match"
            empty="None of the job's keywords were found."
          />
        </section>
      </div>
    </div>
  );
};

export default AnalysisResults;

import React from 'react';
import { Check } from 'lucide-react';

interface AnalysisProgressProps {
  status: 'uploading' | 'processing' | 'completed' | 'failed';
  message: string;
  progress: number;
}

const steps = [
  { key: 'uploading', label: 'Send resume' },
  { key: 'processing', label: 'Compare with the job post' },
  { key: 'completed', label: 'Build your report' },
] as const;

const AnalysisProgress: React.FC<AnalysisProgressProps> = ({ status, message, progress }) => {
  const currentIndex = Math.max(0, steps.findIndex((s) => s.key === status));

  return (
    <section
      aria-live="polite"
      className="mx-auto max-w-xl rounded-xl border border-line bg-white p-8 shadow-panel sm:p-10"
    >
      <h2 className="font-serif text-2xl font-semibold text-ink">Reading your resume</h2>
      <p className="mt-2 text-ink-muted">{message}</p>

      <div
        className="mt-6 h-1.5 w-full overflow-hidden rounded-full bg-line"
        role="progressbar"
        aria-valuemin={0}
        aria-valuemax={100}
        aria-valuenow={progress}
        aria-label="Analysis progress"
      >
        <div
          className="h-full rounded-full bg-accent transition-[width] duration-700 ease-out"
          style={{ width: `${Math.max(progress, 4)}%` }}
        />
      </div>

      <ol className="mt-6 space-y-3">
        {steps.map((step, i) => {
          const done = i < currentIndex;
          const active = i === currentIndex;
          return (
            <li key={step.key} className="flex items-center gap-3 text-sm">
              <span
                className={`flex h-6 w-6 shrink-0 items-center justify-center rounded-full text-xs font-semibold ${
                  done ? 'bg-good text-white' : active ? 'bg-accent text-white' : 'bg-line text-ink-faint'
                }`}
                aria-hidden="true"
              >
                {done ? <Check className="h-3.5 w-3.5" /> : i + 1}
              </span>
              <span className={active ? 'font-semibold text-ink' : done ? 'text-ink-muted' : 'text-ink-faint'}>
                {step.label}
              </span>
            </li>
          );
        })}
      </ol>

      <p className="mt-6 text-sm text-ink-faint">Usually ready in under a minute.</p>
    </section>
  );
};

export default AnalysisProgress;

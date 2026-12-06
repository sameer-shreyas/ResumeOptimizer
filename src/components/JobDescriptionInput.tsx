import React, { useMemo } from 'react';
import {
  JD_MAX_LENGTH,
  JD_MAX_RAW_LENGTH,
  JD_MIN_LENGTH,
  normalizeJobDescription,
} from '../utils/jobDescription';

interface JobDescriptionInputProps {
  id?: string;
  value: string;
  onChange: (value: string) => void;
  placeholder?: string;
}

const JobDescriptionInput: React.FC<JobDescriptionInputProps> = ({
  id = 'job-description',
  value,
  onChange,
  placeholder = 'Paste the full job post: responsibilities, requirements and skills.',
}) => {
  // Count what will actually be sent: extra blank lines and spaces don't count against the limit
  const characterCount = useMemo(() => normalizeJobDescription(value).length, [value]);
  const isOverLimit = characterCount > JD_MAX_LENGTH;
  const isNearLimit = characterCount > JD_MAX_LENGTH * 0.9;
  const isTooShort = characterCount > 0 && characterCount < JD_MIN_LENGTH;

  return (
    <div>
      <div className="relative">
        <textarea
          id={id}
          value={value}
          onChange={(e) => onChange(e.target.value)}
          placeholder={placeholder}
          maxLength={JD_MAX_RAW_LENGTH}
          rows={9}
          aria-invalid={isOverLimit}
          aria-describedby={`${id}-count`}
          className={`block min-h-[220px] w-full resize-y rounded-xl border bg-white px-4 py-3 pb-9 text-[15px] leading-relaxed text-ink placeholder:text-ink-faint focus:outline-none focus:ring-2 focus:ring-offset-0 ${
            isOverLimit
              ? 'border-bad/50 focus:ring-bad/30'
              : 'border-line focus:border-accent/50 focus:ring-accent/20'
          }`}
        />

        <span
          id={`${id}-count`}
          className={`pointer-events-none absolute bottom-3 right-4 text-xs tabular-nums ${
            isNearLimit ? 'font-semibold text-bad' : 'text-ink-faint'
          }`}
        >
          {characterCount.toLocaleString()} / {JD_MAX_LENGTH.toLocaleString()}
        </span>
      </div>

      {isOverLimit && (
        <p role="alert" className="mt-3 text-sm text-bad">
          {(characterCount - JD_MAX_LENGTH).toLocaleString()} characters over the limit. Keep the
          responsibilities and requirements; company intro, benefits and legal text don't affect the
          score.
        </p>
      )}
      {isTooShort && (
        <p className="mt-3 text-sm text-ink-muted">
          Add at least {JD_MIN_LENGTH} characters so there's enough to compare against.
        </p>
      )}
    </div>
  );
};

export default JobDescriptionInput;

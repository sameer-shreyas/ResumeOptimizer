// Job description limits and normalization.
// Keep in sync with backend/ResumeOptim.API/Validators/JobDescriptionText.cs

export const JD_MIN_LENGTH = 50;

// Bounded by the AI provider's per-request token budget (see backend comment)
export const JD_MAX_LENGTH = 10_000;

// Hard cap on raw input before whitespace is collapsed (matches backend's raw ceiling)
export const JD_MAX_RAW_LENGTH = 30_000;

/**
 * Collapses whitespace so pasted job posts (blank lines, indentation) don't waste the
 * character limit: blank-line runs become one newline, space/tab runs one space.
 */
export const normalizeJobDescription = (text: string): string =>
  text
    .replace(/[ \t\f\v ]+/g, ' ')
    .replace(/\s*[\r\n]\s*/g, '\n')
    .trim();

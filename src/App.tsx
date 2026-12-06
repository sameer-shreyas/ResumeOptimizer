import { useState, type FC, type ReactNode } from 'react';
import { AlertCircle, X } from 'lucide-react';
import Header from './components/Header';
import FileUpload from './components/FileUpload';
import JobDescriptionInput from './components/JobDescriptionInput';
import AnalysisResults from './components/AnalysisResults';
import AnalysisProgress from './components/AnalysisProgress';
import EnhancedApp from './components/EnhancedApp';
import {
  analyzeResume,
  AnalysisResult,
  AnalysisProgress as AnalysisProgressType,
  downloadReportPdf,
} from './services/analysisService';
import { JD_MAX_LENGTH, JD_MIN_LENGTH, normalizeJobDescription } from './utils/jobDescription';

// Mirrors the weighting in the backend's AI scoring prompt (AIAnalysisClient.cs)
const scoreWeights = [
  { label: 'Required skills and tools', weight: 40, color: 'bg-ink' },
  { label: 'Relevant experience', weight: 30, color: 'bg-ink/60' },
  { label: 'Degrees and certifications', weight: 20, color: 'bg-ink/35' },
  { label: 'Keyword placement', weight: 10, color: 'bg-ink/15' },
];

const StepHeading: FC<{ step: number; htmlFor: string; children: ReactNode }> = ({
  step,
  htmlFor,
  children,
}) => (
  <div className="mb-4 flex items-center gap-3">
    <span
      className="flex h-7 w-7 items-center justify-center rounded-full bg-ink text-sm font-semibold text-white"
      aria-hidden="true"
    >
      {step}
    </span>
    <label htmlFor={htmlFor} className="text-lg font-semibold text-ink">
      {children}
    </label>
  </div>
);

function App() {
  const [viewMode, setViewMode] = useState<'check' | 'roadmap'>('check');
  const [uploadedFile, setUploadedFile] = useState<File | null>(null);
  const [jobDescription, setJobDescription] = useState('');
  const [isAnalyzing, setIsAnalyzing] = useState(false);
  const [isSaving, setIsSaving] = useState(false);
  const [analysisProgress, setAnalysisProgress] = useState<AnalysisProgressType | null>(null);
  const [analysisResult, setAnalysisResult] = useState<AnalysisResult | null>(null);
  const [showResults, setShowResults] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const handleFileUpload = (file: File) => {
    setUploadedFile(file);
    setAnalysisResult(null);
    setShowResults(false);
    setError(null);
    setAnalysisProgress(null);
  };

  const normalizedJobDescription = normalizeJobDescription(jobDescription);
  const isJobDescriptionValid =
    normalizedJobDescription.length >= JD_MIN_LENGTH &&
    normalizedJobDescription.length <= JD_MAX_LENGTH;

  const handleAnalyze = async () => {
    if (!uploadedFile || !jobDescription.trim()) {
      setError('Add your resume and the job post, then try again.');
      return;
    }
    if (!isJobDescriptionValid) {
      setError(`The job post must be between ${JD_MIN_LENGTH} and ${JD_MAX_LENGTH.toLocaleString()} characters.`);
      return;
    }

    setIsAnalyzing(true);
    setError(null);
    setAnalysisProgress({ status: 'uploading', message: 'Sending your resume…', progress: 5 });

    try {
      const result = await analyzeResume(uploadedFile, normalizedJobDescription, (progress) =>
        setAnalysisProgress(progress)
      );
      setAnalysisResult(result);
      setShowResults(true);
      window.scrollTo({ top: 0 });
    } catch (err) {
      console.error('Analysis failed:', err);
      setError(err instanceof Error ? err.message : 'The analysis didn\'t finish. Try again in a moment.');
    } finally {
      setIsAnalyzing(false);
      setAnalysisProgress(null);
    }
  };

  const handleSaveReport = async () => {
    if (!analysisResult?.reportId) {
      setError('This report isn\'t available for download.');
      return;
    }

    try {
      setIsSaving(true);
      const pdfBlob = await downloadReportPdf(analysisResult.reportId);
      const baseName = analysisResult.fileName?.replace(/\.[^/.]+$/, '') || 'report';
      const filename = `ResumeAnalysis_${baseName}_${new Date().toISOString().slice(0, 10)}.pdf`;

      const url = window.URL.createObjectURL(pdfBlob);
      const a = document.createElement('a');
      a.href = url;
      a.download = filename;
      document.body.appendChild(a);
      a.click();
      window.URL.revokeObjectURL(url);
      document.body.removeChild(a);
    } catch (err) {
      console.error('Failed to save report:', err);
      setError('The PDF couldn\'t be downloaded. Try again in a moment.');
    } finally {
      setIsSaving(false);
    }
  };

  const goHome = () => {
    setViewMode('check');
    setShowResults(false);
    setError(null);
  };

  const canAnalyze = Boolean(uploadedFile) && isJobDescriptionValid && !isAnalyzing;
  const isLanding = !showResults && !isAnalyzing;

  if (viewMode === 'roadmap') {
    return (
      <div>
        <div className="bg-ink">
          <div className="mx-auto max-w-6xl px-4 py-3 sm:px-6">
            <button type="button" onClick={goHome} className="text-sm font-semibold text-white/90 hover:text-white">
              Back to resume check
            </button>
          </div>
        </div>
        <EnhancedApp />
      </div>
    );
  }

  return (
    <div className="flex min-h-screen flex-col">
      <Header onHome={goHome} />

      <div className={`mx-auto w-full max-w-6xl px-4 sm:px-6 ${isLanding ? 'pb-10 pt-12 sm:pb-12 sm:pt-16' : 'pb-6 pt-10'}`}>
        {isLanding ? (
          <>
            <h1 className="max-w-2xl font-serif text-[2.25rem] font-semibold leading-[1.12] tracking-tight text-ink sm:text-5xl">
              See your resume the way an ATS sees it
            </h1>
            <p className="mt-5 max-w-xl text-lg leading-relaxed text-ink-muted">
              Upload your resume, paste the job post, and get a match score with the keywords you're missing and what
              to change.
            </p>
          </>
        ) : (
          <h1 className="font-serif text-3xl font-semibold text-ink">
            {isAnalyzing ? 'Checking your resume' : 'Your match report'}
          </h1>
        )}
      </div>

      <main className="mx-auto w-full max-w-6xl flex-1 px-4 pb-16 sm:px-6">
        {error && (
          <div
            role="alert"
            className="mb-6 flex items-start gap-3 rounded-xl border border-bad/25 bg-bad-soft p-5"
          >
            <AlertCircle className="mt-0.5 h-5 w-5 shrink-0 text-bad" aria-hidden="true" />
            <p className="min-w-0 flex-1 font-medium text-ink">{error}</p>
            <button
              type="button"
              onClick={() => setError(null)}
              className="rounded-md p-1 text-ink-faint hover:text-ink"
              aria-label="Dismiss message"
            >
              <X className="h-5 w-5" />
            </button>
          </div>
        )}

        {isAnalyzing && analysisProgress && (
          <AnalysisProgress
            status={analysisProgress.status}
            message={analysisProgress.message}
            progress={analysisProgress.progress}
          />
        )}

        {isLanding && (
          <>
            <section className="rounded-xl border border-line bg-white shadow-panel">
              <div className="grid lg:grid-cols-2">
                <div className="p-6 sm:p-8">
                  <StepHeading step={1} htmlFor="resume-file">
                    Your resume
                  </StepHeading>
                  <FileUpload onFileUpload={handleFileUpload} uploadedFile={uploadedFile} isProcessing={isAnalyzing} />
                </div>
                <div className="border-t border-line p-6 sm:p-8 lg:border-l lg:border-t-0">
                  <StepHeading step={2} htmlFor="job-description">
                    The job post
                  </StepHeading>
                  <JobDescriptionInput id="job-description" value={jobDescription} onChange={setJobDescription} />
                </div>
              </div>

              <div className="flex flex-col-reverse items-stretch gap-4 border-t border-line px-6 py-5 sm:flex-row sm:items-center sm:justify-between sm:px-8">
                <p className="text-sm text-ink-muted">
                  {canAnalyze
                    ? 'Ready. Results usually take under a minute.'
                    : !uploadedFile
                    ? 'Add your resume to continue.'
                    : 'Paste the job post to continue.'}
                </p>
                <button
                  type="button"
                  onClick={handleAnalyze}
                  disabled={!canAnalyze}
                  className="rounded-md bg-accent px-7 py-3.5 text-base font-semibold text-white transition-colors hover:bg-accent-dark disabled:cursor-not-allowed disabled:bg-line disabled:text-ink-faint"
                >
                  Check my resume
                </button>
              </div>
            </section>

            <section className="mt-12 grid gap-8 lg:grid-cols-[1fr_1.4fr] lg:items-start">
              <div>
                <h2 className="font-serif text-xl font-semibold text-ink">How the score works</h2>
                <p className="mt-2 max-w-md leading-relaxed text-ink-muted">
                  Your resume is compared with the job post the way applicant tracking systems screen candidates.
                  Matching terms count even when they're written differently, like "Postgres" and "PostgreSQL".
                </p>
              </div>
              <div>
                <div className="flex h-3 overflow-hidden rounded-full" aria-hidden="true">
                  {scoreWeights.map((w) => (
                    <div key={w.label} className={w.color} style={{ width: `${w.weight}%` }} />
                  ))}
                </div>
                <dl className="mt-5 grid grid-cols-1 gap-x-6 gap-y-3 sm:grid-cols-2">
                  {scoreWeights.map((w) => (
                    <div key={w.label} className="flex items-center gap-3">
                      <span className={`h-2.5 w-2.5 shrink-0 rounded-full ${w.color}`} aria-hidden="true" />
                      <dt className="text-ink">{w.label}</dt>
                      <dd className="ml-auto font-semibold tabular-nums text-ink">{w.weight}%</dd>
                    </div>
                  ))}
                </dl>
              </div>
            </section>
          </>
        )}

        {showResults && analysisResult && !isAnalyzing && (
          <AnalysisResults
            score={analysisResult.score}
            suggestions={analysisResult.suggestions}
            keywordMatches={analysisResult.keywordMatches}
            missingKeywords={analysisResult.missingKeywords}
            fileName={analysisResult.fileName || uploadedFile?.name || 'resume.pdf'}
            onSaveReport={handleSaveReport}
            onNewCheck={() => setShowResults(false)}
            isSaving={isSaving}
          />
        )}
      </main>

      <footer className="border-t border-line">
        <div className="mx-auto flex max-w-6xl flex-wrap items-center justify-between gap-3 px-4 py-6 text-sm text-ink-faint sm:px-6">
          <span>ResumeOptim.AI</span>
          <button type="button" onClick={() => setViewMode('roadmap')} className="hover:text-ink">
            Product roadmap
          </button>
        </div>
      </footer>
    </div>
  );
}

export default App;

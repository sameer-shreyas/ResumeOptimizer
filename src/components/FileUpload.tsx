import React, { useState, useCallback } from 'react';
import { Upload, FileText, AlertCircle } from 'lucide-react';

interface FileUploadProps {
  onFileUpload: (file: File) => void;
  uploadedFile: File | null;
  isProcessing: boolean;
}

const MAX_FILE_SIZE = 5 * 1024 * 1024;

const validateFile = (file: File): string | null => {
  const name = file.name.toLowerCase();
  if (!name.endsWith('.pdf') && !name.endsWith('.docx')) {
    return 'That file type isn\'t supported. Upload a PDF or DOCX file.';
  }
  if (file.size > MAX_FILE_SIZE) {
    return 'That file is over 5 MB. Export a smaller PDF and try again.';
  }
  return null;
};

const formatFileSize = (bytes: number) => {
  if (bytes < 1024) return `${bytes} B`;
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(0)} KB`;
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
};

const FileUpload: React.FC<FileUploadProps> = ({ onFileUpload, uploadedFile, isProcessing }) => {
  const [isDragOver, setIsDragOver] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const acceptFile = useCallback(
    (file: File | undefined) => {
      if (!file) return;
      const problem = validateFile(file);
      setError(problem);
      if (!problem) onFileUpload(file);
    },
    [onFileUpload]
  );

  const handleDrop = useCallback(
    (e: React.DragEvent) => {
      e.preventDefault();
      setIsDragOver(false);
      acceptFile(e.dataTransfer.files[0]);
    },
    [acceptFile]
  );

  const handleFileInput = (e: React.ChangeEvent<HTMLInputElement>) => {
    acceptFile(e.target.files?.[0]);
    e.target.value = ''; // allow re-selecting the same file after an error
  };

  const zoneState = isDragOver
    ? 'border-accent bg-accent-soft'
    : uploadedFile
    ? 'border-good/50 bg-good-soft'
    : 'border-line bg-paper hover:border-accent/40';

  return (
    <div>
      <div
        className={`relative flex min-h-[220px] flex-col items-center justify-center rounded-xl border-2 border-dashed px-6 py-8 text-center transition-colors focus-within:ring-2 focus-within:ring-accent focus-within:ring-offset-2 ${zoneState} ${
          isProcessing ? 'pointer-events-none opacity-60' : ''
        }`}
        onDragOver={(e) => {
          e.preventDefault();
          setIsDragOver(true);
        }}
        onDragLeave={() => setIsDragOver(false)}
        onDrop={handleDrop}
      >
        <input
          id="resume-file"
          type="file"
          accept=".pdf,.docx"
          onChange={handleFileInput}
          className="absolute inset-0 h-full w-full cursor-pointer opacity-0"
          disabled={isProcessing}
          aria-describedby="resume-file-hint"
        />

        {uploadedFile ? (
          <>
            <FileText className="h-9 w-9 text-good" aria-hidden="true" />
            <p className="mt-3 max-w-full truncate font-semibold text-ink">{uploadedFile.name}</p>
            <p id="resume-file-hint" className="mt-1 text-sm text-ink-muted">
              {formatFileSize(uploadedFile.size)}. Drop or click to replace.
            </p>
          </>
        ) : (
          <>
            <Upload className="h-9 w-9 text-ink-faint" aria-hidden="true" />
            <p className="mt-3 font-semibold text-ink">Drop your resume here, or click to choose a file</p>
            <p id="resume-file-hint" className="mt-1 text-sm text-ink-muted">PDF or DOCX, up to 5 MB</p>
          </>
        )}
      </div>

      {error && (
        <p role="alert" className="mt-3 flex items-start gap-2 text-sm text-bad">
          <AlertCircle className="mt-0.5 h-4 w-4 shrink-0" aria-hidden="true" />
          {error}
        </p>
      )}
    </div>
  );
};

export default FileUpload;

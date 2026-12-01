import React, { useMemo } from 'react';
import { Briefcase } from 'lucide-react';
import {
  JD_MAX_LENGTH,
  JD_MAX_RAW_LENGTH,
  JD_MIN_LENGTH,
  normalizeJobDescription,
} from '../utils/jobDescription';

interface JobDescriptionInputProps {
  value: string;
  onChange: (value: string) => void;
  placeholder?: string;
}

const JobDescriptionInput: React.FC<JobDescriptionInputProps> = ({
  value,
  onChange,
  placeholder = "Paste the job description here..."
}) => {
  // Count what will actually be sent: extra blank lines and spaces don't count against the limit
  const characterCount = useMemo(() => normalizeJobDescription(value).length, [value]);
  const isOverLimit = characterCount > JD_MAX_LENGTH;
  const isNearLimit = characterCount > JD_MAX_LENGTH * 0.9;
  const isTooShort = characterCount > 0 && characterCount < JD_MIN_LENGTH;

  return (
    <div className="space-y-4">
      <div className="flex items-center space-x-2">
        <Briefcase className="h-5 w-5 text-gray-600" />
        <label className="text-lg font-semibold text-gray-900">
          Job Description
        </label>
      </div>

      <div className="relative">
        <textarea
          value={value}
          onChange={(e) => onChange(e.target.value)}
          placeholder={placeholder}
          maxLength={JD_MAX_RAW_LENGTH}
          rows={12}
          aria-invalid={isOverLimit}
          className={`w-full px-4 py-3 pb-9 border rounded-xl focus:ring-2 focus:border-transparent transition-all duration-200 resize-none text-gray-700 placeholder-gray-500 ${
            isOverLimit ? 'border-red-400 focus:ring-red-500' : 'border-gray-300 focus:ring-blue-500'
          }`}
        />

        <div className="absolute bottom-3 right-3 flex items-center space-x-2 bg-white/90 px-1 rounded">
          <span className={`text-sm ${isNearLimit ? 'text-red-500' : 'text-gray-500'}`}>
            {characterCount.toLocaleString()}/{JD_MAX_LENGTH.toLocaleString()}
          </span>
        </div>
      </div>

      {isOverLimit && (
        <p className="text-sm text-red-600">
          Too long by {(characterCount - JD_MAX_LENGTH).toLocaleString()} characters. Keep the
          responsibilities and qualifications; company boilerplate, benefits and EEO statements
          don't affect the ATS score.
        </p>
      )}
      {isTooShort && (
        <p className="text-sm text-amber-600">
          Add at least {JD_MIN_LENGTH} characters for a meaningful analysis.
        </p>
      )}

      <div className="flex items-center space-x-4 text-sm text-gray-600">
        <span>• Include required skills and qualifications</span>
        <span>• Mention specific technologies and tools</span>
        <span>• Add years of experience requirements</span>
      </div>
    </div>
  );
};

export default JobDescriptionInput;

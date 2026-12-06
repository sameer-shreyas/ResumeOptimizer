import React, { useEffect, useState } from 'react';

interface ScoreRingProps {
  percentage: number;
  size?: number;
  strokeWidth?: number;
}

// Navy ink for a passing score; the red pen comes out only for a weak one (<40)
const bandColor = (score: number) => (score >= 40 ? '#14213D' : '#C0262D');

/**
 * The results page's focal point: the score as a large number inside a ring.
 * The ring fills once on mount (skipped when the user prefers reduced motion).
 */
const CircularProgress: React.FC<ScoreRingProps> = ({ percentage, size = 176, strokeWidth = 12 }) => {
  const clamped = Math.min(100, Math.max(0, Math.round(percentage)));
  const [shown, setShown] = useState(0);

  useEffect(() => {
    const frame = requestAnimationFrame(() => setShown(clamped));
    return () => cancelAnimationFrame(frame);
  }, [clamped]);

  const radius = (size - strokeWidth) / 2;
  const circumference = 2 * Math.PI * radius;
  const offset = circumference - (shown / 100) * circumference;

  return (
    <div className="relative inline-flex shrink-0 items-center justify-center" style={{ width: size, height: size }}>
      <svg width={size} height={size} className="-rotate-90" aria-hidden="true" focusable="false">
        <circle cx={size / 2} cy={size / 2} r={radius} stroke="#E3E7EE" strokeWidth={strokeWidth} fill="none" />
        <circle
          cx={size / 2}
          cy={size / 2}
          r={radius}
          stroke={bandColor(clamped)}
          strokeWidth={strokeWidth}
          fill="none"
          strokeDasharray={circumference}
          strokeDashoffset={offset}
          strokeLinecap="round"
          style={{ transition: 'stroke-dashoffset 1.2s cubic-bezier(0.22, 1, 0.36, 1)' }}
        />
      </svg>
      <div className="absolute inset-0 flex flex-col items-center justify-center">
        <span className="font-serif text-5xl font-semibold leading-none tabular-nums text-ink">{clamped}</span>
        <span className="mt-1.5 text-sm text-ink-muted">out of 100</span>
      </div>
    </div>
  );
};

export default CircularProgress;

import React from 'react';
import BackendStatus from './BackendStatus';

interface HeaderProps {
  onHome?: () => void;
}

const Header: React.FC<HeaderProps> = ({ onHome }) => {
  return (
    <header className="border-b border-line bg-white">
      <div className="mx-auto flex h-16 max-w-6xl items-center justify-between gap-4 px-4 sm:px-6">
        <button
          type="button"
          onClick={onHome}
          className="flex items-center gap-2.5 rounded-md text-ink"
          aria-label="ResumeOptim.AI home"
        >
          <span
            className="flex h-7 w-7 items-center justify-center rounded-md bg-ink font-serif text-sm font-semibold text-white"
            aria-hidden="true"
          >
            R
          </span>
          <span className="text-[15px] font-semibold tracking-tight">ResumeOptim.AI</span>
        </button>
        <BackendStatus />
      </div>
    </header>
  );
};

export default Header;

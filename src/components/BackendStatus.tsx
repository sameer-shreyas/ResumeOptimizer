import React, { useState, useEffect } from 'react';
import { checkBackendHealth } from '../services/analysisService';

/**
 * Stays out of the way while the service is up. Only speaks up when the
 * backend can't be reached (e.g. the free Render instance is still waking up).
 */
const BackendStatus: React.FC = () => {
  const [isHealthy, setIsHealthy] = useState<boolean | null>(null);

  useEffect(() => {
    const checkHealth = async () => {
      try {
        setIsHealthy(await checkBackendHealth());
      } catch {
        setIsHealthy(false);
      }
    };

    checkHealth();
    const interval = setInterval(checkHealth, 30000);
    return () => clearInterval(interval);
  }, []);

  if (isHealthy !== false) return null;

  return (
    <p
      role="status"
      className="flex items-center gap-2 rounded-full bg-warn-soft px-3 py-1.5 text-xs font-medium text-warn"
    >
      <span className="h-2 w-2 animate-pulse rounded-full bg-warn" aria-hidden="true" />
      <span className="sm:hidden">Starting up…</span>
      <span className="hidden sm:inline">Service is starting up, this can take a minute</span>
    </p>
  );
};

export default BackendStatus;

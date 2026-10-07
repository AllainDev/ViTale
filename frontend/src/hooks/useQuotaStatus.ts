'use client';
import { useEffect, useState } from 'react';
import { getQuotaStatus, type QuotaStatus } from '@/lib/api/quota';

export function useQuotaStatus(refreshIntervalMs = 30_000) {
  const [status, setStatus] = useState<QuotaStatus | null>(null);
  const [error, setError] = useState<Error | null>(null);

  const refresh = async () => {
    try {
      const s = await getQuotaStatus();
      setStatus(s);
      setError(null);
    } catch (e) {
      setError(e instanceof Error ? e : new Error(String(e)));
    }
  };

  useEffect(() => {
    refresh();
    const id = setInterval(refresh, refreshIntervalMs);
    return () => clearInterval(id);
  }, [refreshIntervalMs]);

  return { status, error, refresh };
}
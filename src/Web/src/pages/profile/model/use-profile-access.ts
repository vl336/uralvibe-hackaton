import { useEffect, useState } from 'react';
import { getCurrentUserAccess, type CurrentUserAccess } from '@/entities/user';
import { useAuth } from '@/features/auth';

type AccessState =
  | { status: 'loading' }
  | { status: 'error' }
  | { status: 'loaded'; access: CurrentUserAccess };

export function useProfileAccess() {
  const { getAccessToken } = useAuth();
  const [state, setState] = useState<AccessState>({ status: 'loading' });
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    const controller = new AbortController();
    const { signal } = controller;

    async function load() {
      try {
        const token = await getAccessToken();
        if (signal.aborted) return;
        if (!token) {
          setState({ status: 'error' });
          return;
        }

        const access = await getCurrentUserAccess(token, signal);
        if (!signal.aborted) setState({ status: 'loaded', access });
      } catch {
        if (!signal.aborted) setState({ status: 'error' });
      }
    }

    void load();
    return () => controller.abort();
  }, [getAccessToken, attempt]);

  function retry() {
    setState({ status: 'loading' });
    setAttempt((current) => current + 1);
  }

  return { state, retry };
}

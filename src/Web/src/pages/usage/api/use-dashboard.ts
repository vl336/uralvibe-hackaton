import { useEffect, useState } from 'react';
import { useAuth } from '@/features/auth';
import { ApiError } from '@/shared/api';
import { getDashboard, type UsageDashboard } from './dashboard';

type State =
  | { status: 'loading' | 'restricted' | 'error' }
  | { status: 'ready'; data: UsageDashboard };

export function useDashboard(days: number) {
  const { getAccessToken, user } = useAuth();
  const [state, setState] = useState<State>({ status: 'loading' });
  const [revision, setRevision] = useState(0);
  const ownerId = user?.canViewUsage ? user.id : null;

  useEffect(() => {
    if (!ownerId) return;
    const controller = new AbortController();
    const { signal } = controller;
    setState({ status: 'loading' });

    async function load() {
      try {
        const token = await getAccessToken();
        if (signal.aborted) return;
        if (!token) {
          setState({ status: 'restricted' });
          return;
        }
        const data = await getDashboard(days, token, signal);
        if (!signal.aborted) setState({ status: 'ready', data });
      } catch (error) {
        if (signal.aborted) return;
        const denied = error instanceof ApiError && (error.status === 401 || error.status === 403);
        setState({ status: denied ? 'restricted' : 'error' });
      }
    }

    void load();
    return () => controller.abort();
  }, [ownerId, getAccessToken, days, revision]);

  return {
    state: ownerId ? state : { status: 'restricted' } as const,
    reload: () => setRevision((value) => value + 1),
  };
}

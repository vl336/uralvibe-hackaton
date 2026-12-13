import { useEffect, useState } from 'react';
import { useAuth } from '@/features/auth';
import { getPersonalUsage, type PersonalUsage } from './personal-usage';

type State = { status: 'loading' | 'error' } | { status: 'ready'; data: PersonalUsage };

export function usePersonalUsage() {
  const { getAccessToken } = useAuth();
  const [state, setState] = useState<State>({ status: 'loading' });
  const [revision, setRevision] = useState(0);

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
        const data = await getPersonalUsage(token, signal);
        if (!signal.aborted) setState({ status: 'ready', data });
      } catch {
        if (!signal.aborted) setState({ status: 'error' });
      }
    }

    void load();
    return () => controller.abort();
  }, [getAccessToken, revision]);

  return {
    state,
    reload() {
      setState({ status: 'loading' });
      setRevision((value) => value + 1);
    },
  };
}

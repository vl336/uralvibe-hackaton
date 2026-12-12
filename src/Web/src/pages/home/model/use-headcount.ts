import { useEffect, useState } from 'react';
import { useAuth } from '@/features/auth';
import { ApiError } from '@/shared/api';
import { getHeadcount, type HeadcountDashboard } from '../api/headcount';

type HeadcountState =
  | { status: 'loading' }
  | { status: 'error'; message: string }
  | { status: 'ready'; data: HeadcountDashboard };

export function useHeadcount() {
  const { getAccessToken } = useAuth();
  const [state, setState] = useState<HeadcountState>({ status: 'loading' });

  useEffect(() => {
    const controller = new AbortController();
    const { signal } = controller;

    async function load() {
      try {
        const token = await getAccessToken();
        if (signal.aborted) return;
        if (!token) {
          setState({ status: 'error', message: 'Сессия истекла. Выполните вход повторно.' });
          return;
        }
        const data = await getHeadcount(token, signal);
        if (!signal.aborted) setState({ status: 'ready', data });
      } catch (error) {
        if (!signal.aborted) {
          setState({
            status: 'error',
            message: error instanceof ApiError ? error.message : 'Не удалось загрузить данные о численности.',
          });
        }
      }
    }

    void load();
    return () => controller.abort();
  }, [getAccessToken]);

  return state;
}

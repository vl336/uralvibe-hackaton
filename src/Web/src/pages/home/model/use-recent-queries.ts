import { useEffect, useState } from 'react';
import { listConversations, type ConversationSummary } from '@/entities/analytics';
import { useAuth } from '@/features/auth';
import { ApiError } from '@/shared/api';

type RecentQueriesState =
  | { status: 'loading' }
  | { status: 'error'; message: string }
  | { status: 'ready'; items: ConversationSummary[] };

export function useRecentQueries() {
  const { getAccessToken } = useAuth();
  const [state, setState] = useState<RecentQueriesState>({ status: 'loading' });
  const [attempt, setAttempt] = useState(0);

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
        const items = await listConversations(token, { limit: 3, signal });
        if (!signal.aborted) setState({ status: 'ready', items });
      } catch (error) {
        if (signal.aborted) return;
        const message = error instanceof ApiError ? error.message : 'Не удалось загрузить историю диалогов.';
        setState({ status: 'error', message });
      }
    }

    void load();
    return () => controller.abort();
  }, [getAccessToken, attempt]);

  function retry() {
    setState({ status: 'loading' });
    setAttempt((value) => value + 1);
  }

  return { state, retry };
}

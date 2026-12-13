import { useEffect, useState } from 'react';
import { deleteConversation, listConversations, renameConversation, setConversationArchived, type ConversationSummary } from '@/entities/analytics';
import { useAuth } from '@/features/auth';
import { ApiError } from '@/shared/api';

const pageSize = 25;

export type DialogChange = { kind: 'rename'; title: string } | { kind: 'delete' | 'archive' | 'restore' };

type Request = { offset: number; archived: boolean; search: string };

type DialogsState = {
  items: ConversationSummary[];
  nextOffset: number | null;
  settledRequest: Request | null;
  error: string | null;
};

export function useDialogs() {
  const { getAccessToken } = useAuth();
  const [request, setRequest] = useState<Request>({ offset: 0, archived: false, search: '' });
  const [state, setState] = useState<DialogsState>({
    items: [],
    nextOffset: null,
    settledRequest: null,
    error: null,
  });
  const loading = state.settledRequest !== request;

  useEffect(() => {
    const controller = new AbortController();
    const { signal } = controller;
    const { offset, archived, search } = request;

    function showError(message: string) {
      if (!signal.aborted) {
        setState((current) => ({ ...current, settledRequest: request, error: message }));
      }
    }

    async function load() {
      try {
        const token = await getAccessToken();
        if (signal.aborted) return;
        if (!token) {
          showError('Сессия истекла. Выполните вход повторно.');
          return;
        }

        const batch = await listConversations(token, { offset, archived, search, limit: pageSize + 1, signal });
        if (signal.aborted) return;

        setState((current) => {
          const items = new Map(
            (offset === 0 ? [] : current.items).map((item) => [item.conversationId, item]),
          );
          for (const item of batch.slice(0, pageSize)) items.set(item.conversationId, item);

          return {
            items: [...items.values()],
            nextOffset: batch.length > pageSize ? offset + pageSize : null,
            settledRequest: request,
            error: null,
          };
        });
      } catch (error) {
        showError(error instanceof ApiError ? error.message : 'Не удалось загрузить историю диалогов.');
      }
    }

    const timer = window.setTimeout(() => void load(), search && offset === 0 ? 250 : 0);
    return () => {
      window.clearTimeout(timer);
      controller.abort();
    };
  }, [getAccessToken, request]);

  async function changeDialog(id: string, change: DialogChange) {
    const token = await getAccessToken();
    if (!token) throw new ApiError('Сессия истекла. Выполните вход повторно.', { status: 401 });

    if (change.kind === 'rename') {
      await renameConversation(id, change.title, token);
      setState((current) => ({
        ...current,
        items: current.items.map((item) => item.conversationId === id ? { ...item, title: change.title } : item),
      }));
      return;
    }

    try {
      if (change.kind === 'delete') await deleteConversation(id, token);
      else await setConversationArchived(id, change.kind === 'archive', token);
    } catch (error) {
      if (!(error instanceof ApiError && error.status === 404)) throw error;
    }

    setState((current) => ({
      ...current,
      items: current.items.filter((item) => item.conversationId !== id),
      nextOffset: current.nextOffset === null ? null : current.nextOffset - 1,
    }));
  }

  return {
    items: loading && request.offset === 0 ? [] : state.items,
    archived: request.archived,
    search: request.search,
    setSearch: (search: string) => setRequest({ ...request, search, offset: 0 }),
    setArchived: (archived: boolean) => setRequest({ ...request, archived, offset: 0 }),
    loading,
    error: loading ? null : state.error,
    hasMore: state.nextOffset !== null && !(loading && request.offset === 0),
    loadMore: () => {
      if (!loading && state.nextOffset !== null) setRequest({ ...request, offset: state.nextOffset });
    },
    retry: () => setRequest({ ...request, offset: state.nextOffset ?? 0 }),
    changeDialog,
  };
}

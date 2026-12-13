import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import {
  type Dashboard, type DashboardSource, type DashboardWidget,
  getDashboard, loadLibrary, refreshDashboard, removeDashboard, revokeDashboardLink, saveDashboard, shareDashboard,
} from '@/entities/dashboard';
import { useAuth } from '@/features/auth';
import { ApiError } from '@/shared/api';

export type BoardOptions = {
  id: string;
  conversationId?: string;
  share: string | null;
  white: boolean;
  persist?: typeof saveDashboard;
  onSaved: (board: Dashboard) => void;
  onRemoved: (id: string) => void;
};

export function useDashboard(options: BoardOptions) {
  const { id, conversationId: conversation, share, white, persist, onSaved, onRemoved } = options;
  const { getAccessToken } = useAuth();
  const [saved, setSaved] = useState<Dashboard>();
  const [library, setLibrary] = useState<DashboardSource[]>([]);
  const [title, setTitle] = useState('Новый дашборд');
  const [widgets, setWidgets] = useState<DashboardWidget[]>([]);
  const [editing, setEditing] = useState(id === 'new');
  const [unavailable, setUnavailable] = useState(false);
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(true);
  const [pending, setPending] = useState<'refresh' | 'action'>();
  const [refreshedAt, setRefreshedAt] = useState<string>();
  const locked = useRef(false);
  const mounted = useRef(false);
  const [notice, setNotice] = useState('');
  const [link, setLink] = useState('');
  const [history, setHistory] = useState<DashboardWidget[][]>([]);
  const conversationId = saved?.conversationId ?? conversation;
  const dirty = saved ? title !== saved.title || widgets !== saved.widgets : widgets.length > 0;
  const { sources, previews } = useMemo(() => {
    const all = new Map(library.map(item => [item.id, item]));
    saved?.sources.forEach(item => all.set(item.id, item));
    const previews = library.map(item => all.get(item.id) ?? item);
    return { sources: [...all.values()], previews };
  }, [library, saved]);

  function reset(board: Dashboard) {
    setSaved(board);
    setTitle(board.title);
    setWidgets(board.widgets);
    setHistory([]);
    setEditing(false);
  }

  useEffect(() => {
    mounted.current = true;
    const controller = new AbortController();
    const { signal } = controller;
    async function init() {
      const token = await getAccessToken();
      if (!token || signal.aborted) return;
      if (id === 'new') {
        if (!conversation) { setError('Сначала выберите диалог.'); return; }
        const items = await loadLibrary(conversation, token, signal);
        if (!signal.aborted) setLibrary(items);
      } else {
        const board = await getDashboard(id, token, share, signal);
        if (conversation && board.conversationId !== conversation) {
          setError('Дашборд из другого диалога недоступен на этой вкладке.');
          return;
        }
        if (!signal.aborted) reset(board);
      }
    }
    void init().catch(err => {
      if (!signal.aborted) setError(err instanceof ApiError ? err.message : 'Не удалось открыть дашборд.');
    }).finally(() => { if (!signal.aborted) setLoading(false); });
    return () => {
      mounted.current = false;
      controller.abort();
    };
  }, [conversation, id, share, getAccessToken]);

  useEffect(() => {
    if (!dirty) return;
    const warn = (event: BeforeUnloadEvent) => { event.preventDefault(); event.returnValue = true; };
    window.addEventListener('beforeunload', warn);
    return () => window.removeEventListener('beforeunload', warn);
  }, [dirty]);

  const reload = useCallback(async (signal: AbortSignal) => {
    const token = await getAccessToken();
    if (!token || signal.aborted) return;
    if (!conversationId) return;
    const items = await loadLibrary(conversationId, token, signal);
    if (!signal.aborted) setLibrary(items);
  }, [conversationId, getAccessToken]);

  async function perform(task: (token: string) => Promise<void>, action: 'refresh' | 'action' = 'action') {
    if (locked.current) return false;
    locked.current = true;
    setPending(action);
    setNotice('');
    try {
      const token = await getAccessToken();
      if (!token || !mounted.current) return false;
      await task(token);
      return true;
    } catch (err) {
      const message = err instanceof ApiError ? err.message : 'Не удалось выполнить действие. Повторите попытку.';
      setNotice(action === 'refresh' ? `${message} Показаны предыдущие данные.` : message);
      return false;
    } finally {
      locked.current = false;
      setPending(undefined);
    }
  }

  const save = () => perform(async token => {
    if (!conversationId) return;
    const saveBoard = persist ?? saveDashboard;
    const board = await saveBoard({ title: title.trim(), conversationId, widgets }, token, saved?.id, saved?.version);
    reset(board);
    setRefreshedAt(undefined);
    onSaved(board);
    if (!persist) setNotice('Дашборд сохранён.');
  });

  const remove = () => {
    if (!window.confirm(`Удалить дашборд «${title}»? Диалог и отчёты сохранятся.`)) return;
    void perform(async token => {
      await removeDashboard(id, token);
      onRemoved(id);
    });
  };

  const edit = () => perform(async token => {
    if (!conversationId) return;
    try {
      setLibrary(await loadLibrary(conversationId, token));
      setUnavailable(false);
    } catch (error) {
      if (!(error instanceof ApiError) || error.status !== 404) throw error;
      setLibrary([]);
      setUnavailable(true);
      setNotice('Диалог удалён. Можно менять расположение и размеры сохранённых виджетов.');
    }
    setEditing(true);
  });

  const refresh = (automatic: boolean) => perform(async token => {
    const board = await refreshDashboard(id, token);
    reset(board);
    setRefreshedAt(board.updatedAt);
    if (!automatic) setNotice('Данные обновлены.');
  }, 'refresh');

  const openLink = () => perform(async token => {
    const result = await shareDashboard(id, token);
    const url = new URL('/workspace', window.location.origin);
    url.searchParams.set('dashboardId', id);
    if (white) url.searchParams.set('theme', 'white');
    url.searchParams.set('shareToken', result.token);
    setLink(url.href);
  });

  const revoke = () => perform(async token => {
    await revokeDashboardLink(id, token);
    setLink('');
    setNotice('Доступ по ссылке отозван.');
  });

  function change(next: DashboardWidget[]) {
    setHistory(items => [...items.slice(-29), widgets]);
    setWidgets(next);
  }

  function undo() {
    const previous = history.at(-1);
    if (previous) { setWidgets(previous); setHistory(history.slice(0, -1)); }
  }

  return {
    saved, conversationId, title, setTitle, widgets, sources, library: previews, editing, notice, setNotice,
    dirty, loading, error, save, edit, refresh, link, setLink, openLink, revoke, change, reload, remove,
    busy: Boolean(pending), refreshing: pending === 'refresh', refreshedAt,
    unavailable, canUndo: Boolean(history.length), undo, cancel: () => saved && reset(saved),
  };
}

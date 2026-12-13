import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { useNavigate } from 'react-router';
import {
  type Dashboard, type DashboardSource, type DashboardWidget,
  getDashboard, loadLibrary, refreshDashboard, revokeDashboardLink, saveDashboard, shareDashboard,
} from '@/entities/dashboard';
import { useAuth } from '@/features/auth';
import { ApiError } from '@/shared/api';

export type BoardRoute = { id: string; conversation: string; share: string | null; white: boolean };

export function useDashboard({ id, conversation, share, white }: BoardRoute) {
  const { getAccessToken } = useAuth();
  const navigate = useNavigate();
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
  const [notice, setNotice] = useState('');
  const [link, setLink] = useState('');
  const [history, setHistory] = useState<DashboardWidget[][]>([]);
  const conversationId = saved?.conversationId ?? conversation;
  const dirty = saved ? title !== saved.title || widgets !== saved.widgets : widgets.length > 0;
  const suffix = white ? '?theme=white' : '';
  const sources = useMemo(() => {
    const all = new Map(library.map(item => [item.id, item]));
    saved?.sources.forEach(item => all.set(item.id, item));
    return [...all.values()];
  }, [library, saved]);

  function reset(board: Dashboard) {
    setSaved(board);
    setTitle(board.title);
    setWidgets(board.widgets);
    setHistory([]);
    setEditing(false);
  }

  useEffect(() => {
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
        if (!signal.aborted) reset(board);
      }
    }
    void init().catch(err => {
      if (!signal.aborted) setError(err instanceof ApiError ? err.message : 'Не удалось открыть дашборд.');
    }).finally(() => { if (!signal.aborted) setLoading(false); });
    return () => controller.abort();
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
      if (!token) return false;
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
    const board = await saveDashboard({ title: title.trim(), conversationId, widgets }, token, saved?.id, saved?.version);
    reset(board);
    setRefreshedAt(undefined);
    if (!saved) navigate('/dashboards/' + board.id + suffix, { replace: true });
    else setNotice('Дашборд сохранён.');
  });

  const edit = () => perform(async token => {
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
    const url = new URL('/dashboards/' + id + suffix, window.location.origin);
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

  function back() {
    if (!dirty || window.confirm('Выйти без сохранения изменений?')) navigate('/dashboards' + suffix);
  }

  return {
    saved, conversationId, title, setTitle, widgets, sources, library, editing, notice, setNotice,
    dirty, loading, error, save, edit, refresh, link, setLink, openLink, revoke, change, reload, back,
    busy: Boolean(pending), refreshing: pending === 'refresh', refreshedAt,
    unavailable, canUndo: Boolean(history.length), undo, cancel: () => saved && reset(saved),
  };
}

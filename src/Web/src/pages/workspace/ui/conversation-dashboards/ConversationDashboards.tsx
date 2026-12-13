import { useEffect, useState } from 'react';
import { type Dashboard, type DashboardSummary, listDashboards, type saveDashboard } from '@/entities/dashboard';
import { useAuth } from '@/features/auth';
import { ApiError } from '@/shared/api';
import { Button } from '@/shared/ui/button/Button';
import { DashboardBuilder } from '@/widgets/dashboard-builder';
import styles from './ConversationDashboards.module.css';

type Props = {
  conversationId: string;
  dashboardId: string | null;
  share: string | null;
  resultId?: string;
  persist?: typeof saveDashboard;
  white: boolean;
  active: boolean;
  onDirtyChange: (dirty: boolean) => void;
};

export default function ConversationDashboards(props: Props) {
  const { conversationId, dashboardId, share } = props;
  const linked = Boolean(dashboardId && dashboardId !== 'new');
  const { getAccessToken } = useAuth();
  const [boards, setBoards] = useState<DashboardSummary[]>();
  const [selected, setSelected] = useState<string | undefined>(dashboardId ?? undefined);
  const [error, setError] = useState('');
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    if (linked) return;
    const controller = new AbortController();
    const { signal } = controller;
    async function load() {
      const token = await getAccessToken();
      if (signal.aborted) return;
      if (!token) throw new Error();
      const items = await listDashboards(conversationId, token, signal);
      if (!signal.aborted) setBoards(items.filter(item => item.conversationId === conversationId));
    }
    void load().catch(reason => {
      if (!signal.aborted) setError(reason instanceof ApiError ? reason.message : 'Не удалось загрузить дашборды диалога.');
    });
    return () => controller.abort();
  }, [getAccessToken, conversationId, attempt, linked]);

  function onSaved({ id, conversationId, title, widgets, updatedAt, version }: Dashboard) {
    const summary = { id, conversationId, title, updatedAt, version, widgetCount: widgets.length };
    setBoards(items => [summary, ...(items ?? []).filter(item => item.id !== id)]);
    setSelected(id);
  }

  function onRemoved(id: string) {
    setBoards(items => items?.filter(item => item.id !== id));
    setSelected(undefined);
  }

  function retry() {
    setError('');
    setBoards(undefined);
    setSelected(undefined);
    setAttempt(value => value + 1);
  }

  if (!linked && !boards) return <div className={styles.state} role="status">
    {error || 'Загружаем дашборды диалога…'}
    {error && <Button onClick={retry}>Повторить</Button>}
  </div>;

  const id = selected ?? dashboardId ?? boards?.[0]?.id ?? 'new';
  return <DashboardBuilder key={id + ':' + attempt} id={id} white={props.white} active={props.active}
    conversationId={linked ? undefined : conversationId} share={linked ? share : null}
    persist={props.persist} boards={boards ?? []} resultId={props.resultId} onSelect={setSelected} onSaved={onSaved}
    onRemoved={onRemoved} onDirtyChange={props.onDirtyChange} onRetry={retry} />;
}

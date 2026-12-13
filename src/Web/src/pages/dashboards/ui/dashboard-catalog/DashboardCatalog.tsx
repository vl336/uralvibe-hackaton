import { useEffect, useState } from 'react';
import { Link } from 'react-router';
import { listConversations, type ConversationSummary } from '@/entities/analytics';
import { listDashboards, removeDashboard, type DashboardSummary } from '@/entities/dashboard';
import { getUserRoleLabel } from '@/entities/user';
import { useAuth } from '@/features/auth';
import { ApiError } from '@/shared/api';
import { Button } from '@/shared/ui/button/Button';
import { AppSectionLayout } from '@/widgets/app-section-layout';
import styles from './DashboardCatalog.module.css';

const date = new Intl.DateTimeFormat('ru-RU', { day: 'numeric', month: 'long', year: 'numeric' });
const limit = 20;

export function DashboardCatalog({ white }: { white: boolean }) {
  const { user, getAccessToken } = useAuth();
  const [boards, setBoards] = useState<DashboardSummary[]>([]);
  const [conversations, setConversations] = useState<ConversationSummary[]>([]);
  const [choosing, setChoosing] = useState(false);
  const [loading, setLoading] = useState(true);
  const [more, setMore] = useState(false);
  const [offset, setOffset] = useState(0);
  const [notice, setNotice] = useState('');
  const theme = white ? '?theme=white' : '';

  useEffect(() => {
    const controller = new AbortController();
    const { signal } = controller;
    async function init() {
      const token = await getAccessToken();
      if (!token || signal.aborted) return;
      if (choosing) {
        const items = await listConversations(token, { signal, offset, limit });
        if (signal.aborted) return;
        setConversations(previous => offset ? [...previous, ...items] : items);
        setMore(items.length === limit);
      } else {
        const data = await listDashboards(token, signal);
        if (!signal.aborted) setBoards(data);
      }
    }
    setLoading(true);
    void init().catch(err => {
      if (!signal.aborted) setNotice(err instanceof ApiError ? err.message : 'Не удалось загрузить список.');
    }).finally(() => { if (!signal.aborted) setLoading(false); });
    return () => controller.abort();
  }, [getAccessToken, choosing, offset]);

  async function remove(item: DashboardSummary) {
    if (!window.confirm(`Удалить дашборд «${item.title}»? Диалог и отчёты сохранятся.`)) return;
    try {
      const token = await getAccessToken();
      if (!token) return;
      await removeDashboard(item.id, token);
      setBoards(previous => previous.filter(board => board.id !== item.id));
      setNotice('Дашборд удалён.');
    } catch (err) {
      setNotice(err instanceof ApiError ? err.message : 'Не удалось удалить дашборд.');
    }
  }

  return <AppSectionLayout section="dashboards" breadcrumb="Дашборды" white={white}
    role={user ? getUserRoleLabel(user.role) : ''} notice={notice} onDismissNotice={() => setNotice('')}>
    <div className={styles.heading}>
      <div>
        <h1>{choosing ? 'Выберите диалог' : 'Дашборды'}</h1>
        <p>{choosing ? 'В конструкторе появятся все доступные результаты этого диалога.'
          : 'Соберите графики, таблицы и выводы из одного диалога на общей сетке.'}</p>
      </div>
      <Button variant={choosing ? 'secondary' : 'primary'} onClick={() => {
        setOffset(0); setConversations([]); setMore(false); setChoosing(!choosing);
      }}>{choosing ? 'К дашбордам' : 'Создать дашборд'}</Button>
    </div>
    {choosing ? <>
      {conversations.map(item => (
        <Link key={item.conversationId} className={styles.row} to={`/dashboards/new?conversationId=${item.conversationId}${white ? '&theme=white' : ''}`}>
          <span>{item.title || item.firstQuestion}</span><small>{date.format(new Date(item.updatedAt))} →</small>
        </Link>
      ))}
      {!loading && more && <Button variant="secondary" onClick={() => setOffset(offset + limit)}>Показать ещё</Button>}
      {!loading && !conversations.length && <p>Пока нет диалогов. <Link to={'/workspace' + theme}>Задать вопрос агенту</Link></p>}
    </> : <>
      {!loading && !boards.length && <div className={styles.empty}>
        <h2>Здесь появятся ваши дашборды</h2>
        <p>Нажмите «Создать дашборд» и выберите диалог с агентом.</p>
      </div>}
      <div className={styles.cards}>{boards.map(item => <article key={item.id}>
        <Link to={'/dashboards/' + item.id + theme}>
          <div className={styles.symbol} aria-hidden="true"><i /><i /><i /></div>
          <h2>{item.title}</h2>
          <small>Виджетов {item.widgetCount} · {date.format(new Date(item.updatedAt))}</small>
        </Link>
        <button aria-label={`Удалить дашборд «${item.title}»`} title="Удалить дашборд" onClick={() => void remove(item)}>×</button>
      </article>)}</div>
    </>}
    {loading && <p role="status">Загрузка…</p>}
  </AppSectionLayout>;
}

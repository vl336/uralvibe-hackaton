import { Link } from 'react-router';
import { Button } from '@/shared/ui/button/Button';
import paper from '../../assets/recent-queries-paper.png';
import { useRecentQueries } from '../../model/use-recent-queries';
import { HomeSurface } from '../home-surface/HomeSurface';
import styles from './RecentQueries.module.css';

const dateFormatter = new Intl.DateTimeFormat('ru-RU', { day: 'numeric', month: 'short' });
const timeFormatter = new Intl.DateTimeFormat('ru-RU', { hour: '2-digit', minute: '2-digit' });

function formatUpdatedAt(value: string) {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return '';
  const today = new Date();
  if (today.toDateString() === date.toDateString()) return `Сегодня, ${timeFormatter.format(date)}`;
  today.setDate(today.getDate() - 1);
  if (today.toDateString() === date.toDateString()) return 'Вчера';
  return dateFormatter.format(date);
}

export function RecentQueries({ themeSearch }: { themeSearch: string }) {
  const { state, retry } = useRecentQueries();

  return (
    <HomeSurface id="recent-queries-title" paper={paper} className={styles.card}>
      <header className={styles.header}>
        <h2 id="recent-queries-title">Недавние запросы</h2>
        <Link to={{ pathname: '/workspace', search: themeSearch, hash: '#workspace-dialogs' }}>
          Смотреть все <span aria-hidden="true">→</span>
        </Link>
      </header>
      {state.status === 'loading' && <p className={styles.status} role="status">Загрузка запросов…</p>}
      {state.status === 'error' && (
        <div role="alert" className={styles.status}>
          <span>{state.message}</span>
          <Button size="compact" variant="secondary" onClick={retry}>Повторить</Button>
        </div>
      )}
      {state.status === 'ready' && (
        state.items.length === 0 ? <p className={styles.status}>Здесь появятся ваши запросы.</p> : (
          <ul className={styles.list}>
            {state.items.map((item) => {
              const search = new URLSearchParams(themeSearch);
              search.set('conversationId', item.conversationId);
              return (
                <li key={item.conversationId}>
                  <Link to={{ pathname: '/workspace', search: search.toString() }}>
                    <span>{item.firstQuestion}</span>
                    <time dateTime={item.updatedAt}>{formatUpdatedAt(item.updatedAt)}</time>
                  </Link>
                </li>
              );
            })}
          </ul>
        )
      )}
    </HomeSurface>
  );
}

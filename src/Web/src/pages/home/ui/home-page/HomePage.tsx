import { useCallback, useEffect, useState } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router';
import { listConversations, type ConversationSummary } from '@/entities/analytics';
import { useAuth } from '@/features/auth';
import { ApiError } from '@/shared/api';
import grain from '@/shared/styles/page-grain.module.css';
import { Button } from '@/shared/ui/button/Button';
import { QueryComposer } from '../query-composer/QueryComposer';
import styles from './HomePage.module.css';

const dateFormatter = new Intl.DateTimeFormat('ru-RU', {
  day: 'numeric',
  month: 'short',
  hour: '2-digit',
  minute: '2-digit',
});

function formatUpdatedAt(iso: string): string {
  const date = new Date(iso);
  return Number.isNaN(date.getTime()) ? '' : dateFormatter.format(date);
}

export function HomePage() {
  const { user, getAccessToken, logout } = useAuth();
  const navigate = useNavigate();
  const [params, setParams] = useSearchParams();
  const white = params.get('theme') === 'white';
  const themeSuffix = params.get('theme') === 'white' ? '&theme=white' : '';
  const workspaceBase = white ? '/workspace?theme=white' : '/workspace';

  const [isLoggingOut, setIsLoggingOut] = useState(false);
  const [conversations, setConversations] = useState<ConversationSummary[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const loadConversations = useCallback(async (signal?: AbortSignal) => {
    setLoading(true);
    setError(null);
    try {
      const token = await getAccessToken();
      if (!token) {
        return;
      }
      const items = await listConversations(token, { limit: 10, signal });
      if (!signal?.aborted) {
        setConversations(items);
      }
    } catch (err) {
      if (signal?.aborted) {
        return;
      }
      if (err instanceof ApiError) {
        setError(err.message);
      } else {
        setError('Не удалось загрузить историю диалогов.');
      }
    } finally {
      if (!signal?.aborted) {
        setLoading(false);
      }
    }
  }, [getAccessToken]);

  useEffect(() => {
    const controller = new AbortController();
    void loadConversations(controller.signal);
    return () => controller.abort();
  }, [loadConversations]);

  function toggleTheme() {
    setParams((current) => {
      const next = new URLSearchParams(current);
      next.set('theme', white ? 'paper' : 'white');
      return next;
    }, { replace: true });
  }

  async function handleLogout() {
    if (isLoggingOut) return;
    setIsLoggingOut(true);
    try {
      await logout();
    } catch {
      // AuthProvider clears local session even if logout request fails.
    } finally {
      setIsLoggingOut(false);
    }
  }

  function handleAskQuestion(question: string) {
    const conversationId = crypto.randomUUID();
    navigate(`/workspace?conversationId=${conversationId}${themeSuffix}`, {
      state: { initialQuestion: question },
    });
  }

  return (
    <div className={`${styles.page} ${grain.grain}`}>
      <header className={styles.topbar}>
        <Link className={styles.brand} to={white ? '/?theme=white' : '/'}>
          Metron
        </Link>
        <div className={styles.userBar}>
          {user?.canViewUsage && (
            <Link className={styles.historyLink} to={white ? '/usage?theme=white' : '/usage'}>
              Статистика
            </Link>
          )}
          {user && (
            <span className={styles.userMeta}>
              <span className={styles.userName}>{user.name}</span> · {user.role}
            </span>
          )}
          <Button variant="secondary" size="compact" onClick={toggleTheme}>
            {white ? 'Тема Paper' : 'Тема White'}
          </Button>
          <Button variant="secondary" size="compact" onClick={handleLogout} disabled={isLoggingOut}>
            {isLoggingOut ? 'Выход…' : 'Выйти'}
          </Button>
        </div>
      </header>

      <main className={styles.main}>
        <section className={styles.hero} aria-label="Новый аналитический запрос">
          <h1 className={styles.heading}>Аналитика персонала Metron</h1>
          <p className={styles.subtitle}>
            Задайте вопрос на естественном языке — агент подготовит SQL, таблицу, график и текстовый вывод.
          </p>
          <QueryComposer onSubmit={handleAskQuestion} />
        </section>

        <section className={styles.history} aria-label="Недавние диалоги">
          <div className={styles.historyHeader}>
            <h2 className={styles.historyHeading}>Недавние диалоги</h2>
            <Link className={styles.historyLink} to={workspaceBase}>
              Открыть рабочее пространство
            </Link>
          </div>

          {loading ? (
            <p className={styles.stateText}>Загрузка диалогов…</p>
          ) : error ? (
            <div className={styles.errorBox} role="alert">
              <span>{error}</span>
              <Button variant="secondary" size="compact" onClick={() => void loadConversations()}>
                Повторить
              </Button>
            </div>
          ) : conversations.length === 0 ? (
            <p className={styles.stateText}>
              Пока нет сохранённых диалогов. Задайте первый вопрос в строке выше.
            </p>
          ) : (
            <ul className={styles.list}>
              {conversations.map((item) => (
                <li key={item.conversationId}>
                  <Link
                    className={styles.itemLink}
                    to={`/workspace?conversationId=${encodeURIComponent(item.conversationId)}${themeSuffix}`}
                  >
                    <span className={styles.itemTitle}>{item.firstQuestion}</span>
                    <span className={styles.itemDate}>{formatUpdatedAt(item.updatedAt)}</span>
                  </Link>
                </li>
              ))}
            </ul>
          )}
        </section>
      </main>
    </div>
  );
}

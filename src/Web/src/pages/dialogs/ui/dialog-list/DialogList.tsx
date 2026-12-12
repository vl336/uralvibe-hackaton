import { Link } from 'react-router';
import type { ConversationSummary } from '@/entities/analytics';
import styles from './DialogList.module.css';

const dateFormatter = new Intl.DateTimeFormat('ru-RU', {
  dateStyle: 'medium',
  timeStyle: 'short',
});

type Props = {
  items: readonly ConversationSummary[];
  themeSearch: string;
};

export function DialogList({ items, themeSearch }: Props) {
  return (
    <ul className={styles.list} aria-label="История диалогов">
      {items.map(({ conversationId, firstQuestion, updatedAt }) => {
        const search = new URLSearchParams(themeSearch);
        search.set('conversationId', conversationId);
        const date = new Date(updatedAt);

        return (
          <li key={conversationId}>
            <Link className={styles.link} to={{ pathname: '/workspace', search: search.toString(), hash: '#workspace-chat' }}>
              <span className={styles.title}>{firstQuestion}</span>
              {!Number.isNaN(date.getTime()) && (
                <time dateTime={updatedAt} className={styles.date}>{dateFormatter.format(date)}</time>
              )}
              <span className={styles.arrow} aria-hidden="true">→</span>
            </Link>
          </li>
        );
      })}
    </ul>
  );
}

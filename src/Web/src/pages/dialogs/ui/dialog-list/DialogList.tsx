import { Link } from 'react-router';
import type { ConversationSummary } from '@/entities/analytics';
import { ActionMenu } from '@/shared/ui/action-menu/ActionMenu';
import type { DialogChange } from '../../model/use-dialogs';
import styles from './DialogList.module.css';

const dateFormatter = new Intl.DateTimeFormat('ru-RU', {
  dateStyle: 'medium',
  timeStyle: 'short',
});

type Props = {
  items: readonly ConversationSummary[];
  themeSearch: string;
  loading: boolean;
  archived: boolean;
  onAction: (item: ConversationSummary, kind: DialogChange['kind']) => void;
};

export function DialogList({ items, themeSearch, loading, archived, onAction }: Props) {
  return (
    <ul className={styles.list} aria-label="История диалогов">
      {items.map((item) => {
        const { conversationId, firstQuestion, updatedAt, title } = item;
        const search = new URLSearchParams(themeSearch);
        search.set('conversationId', conversationId);
        const date = new Date(updatedAt);

        return (
          <li key={conversationId} className={styles.row}>
            <Link className={styles.link} to={{ pathname: '/workspace', search: search.toString(), hash: '#workspace-chat' }}>
              <span className={styles.title}>{title ?? firstQuestion}</span>
              {!Number.isNaN(date.getTime()) && (
                <time dateTime={updatedAt} className={styles.date}>{dateFormatter.format(date)}</time>
              )}
            </Link>
            <ActionMenu
              label={`Действия чата «${title ?? firstQuestion}»`}
              compact
              align="end"
              items={[
                { id: 'rename', label: 'Переименовать чат', disabled: loading, onSelect: () => onAction(item, 'rename') },
                { id: 'archive', label: archived ? 'Восстановить чат' : 'В архив', disabled: loading,
                  onSelect: () => onAction(item, archived ? 'restore' : 'archive') },
                { id: 'delete', label: 'Удалить чат', disabled: loading, onSelect: () => onAction(item, 'delete') },
              ]}
            />
          </li>
        );
      })}
    </ul>
  );
}

import { useEffect, useRef } from 'react';
import { Button } from '@/shared/ui/button/Button';
import { IconButton } from '@/shared/ui/icon-button/IconButton';
import styles from './ConversationHistory.module.css';

export type WorkspaceConversation = {
  id: string;
  title: string;
  updatedLabel: string;
};

type Props = {
  conversations: readonly WorkspaceConversation[];
  activeId: string;
  onClose: () => void;
  onCreate: () => void;
  onSelect: (id: string) => void;
};

export function ConversationHistory({ conversations, activeId, onClose, onCreate, onSelect }: Props) {
  const closeButton = useRef<HTMLButtonElement>(null);

  useEffect(() => {
    closeButton.current?.focus({ preventScroll: true });
  }, []);

  return (
    <aside
      className={styles.history}
      id="workspace-dialogs"
      aria-labelledby="conversation-history-heading"
      onKeyDown={(event) => {
        if (event.key === 'Escape') {
          event.stopPropagation();
          onClose();
        }
      }}
    >
      <header className={styles.heading}>
        <h2 id="conversation-history-heading">Диалоги</h2>
        <IconButton ref={closeButton} icon="close" className={styles.close} aria-label="Закрыть историю диалогов" onClick={onClose} />
      </header>
      <Button variant="secondary" size="compact" fullWidth onClick={onCreate}>+ Новый диалог</Button>
      <div className={styles.recent}>
        <h3 id="recent-conversations-heading">Недавние</h3>
        <ul className={styles.list} aria-labelledby="recent-conversations-heading">
          {conversations.map(({ id, title, updatedLabel }) => (
            <li key={id}>
              <button
                type="button"
                className={styles.item}
                aria-current={id === activeId ? 'true' : undefined}
                onClick={() => onSelect(id)}
              >
                <span>{title}</span>
                <span>{updatedLabel}</span>
              </button>
            </li>
          ))}
        </ul>
      </div>
      <p className={styles.footer}>Текущий диалог открыт в рабочей области.</p>
    </aside>
  );
}

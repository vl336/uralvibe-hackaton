import { useEffect, useRef } from 'react';
import type { ChatMessage } from '@/entities/analytics';
import { ActionMenu } from '@/shared/ui/action-menu/ActionMenu';
import { Button } from '@/shared/ui/button/Button';
import { IconButton } from '@/shared/ui/icon-button/IconButton';
import { MarkdownText } from '@/shared/ui/markdown-text/MarkdownText';
import check from '../../assets/check.svg';
import sparkle from '../../assets/sparkle.svg';
import { ChatComposer } from '../chat-composer/ChatComposer';
import styles from './ChatPanel.module.css';

type Props = {
  title: string;
  white: boolean;
  messages: readonly ChatMessage[];
  isStreaming: boolean;
  streamingAnswer: string;
  activeTool: string | null;
  loadingHistory: boolean;
  hasSql: boolean;
  onSend: (text: string) => void;
  onCancel: () => void;
  onNewChat: () => void;
  onClose: () => void;
};

export function ChatPanel({
  title,
  white,
  messages,
  isStreaming,
  streamingAnswer,
  activeTool,
  loadingHistory,
  hasSql,
  onSend,
  onCancel,
  onNewChat,
  onClose,
}: Props) {
  const log = useRef<HTMLDivElement>(null);
  const previousCount = useRef(messages.length);

  useEffect(() => {
    if (log.current && (messages.length > previousCount.current || isStreaming)) {
      log.current.scrollTop = log.current.scrollHeight;
    }
    previousCount.current = messages.length;
  }, [messages.length, isStreaming, streamingAnswer]);

  return (
    <aside className={styles.panel} aria-labelledby="workspace-chat-heading" id="workspace-chat">
      <header className={styles.header}>
        <h2 id="workspace-chat-heading">{title}</h2>
        <ActionMenu
          label="Действия чата"
          compact
          items={[
            { id: 'new', label: 'Новый чат', onSelect: onNewChat },
            { id: 'close', label: 'Закрыть чат', onSelect: onClose },
          ]}
        />
        <IconButton icon="close" aria-label="Закрыть чат" onClick={onClose} />
      </header>
      <div className={styles.log} ref={log} role="log" aria-label="Сообщения чата" tabIndex={0}>
        {loadingHistory && (
          <p style={{ color: 'var(--text-secondary)', fontSize: '14px' }}>Загрузка истории диалога…</p>
        )}
        {!loadingHistory && messages.length === 0 && !isStreaming && (
          <p style={{ color: 'var(--text-secondary)', fontSize: '14px' }}>
            Задайте вопрос о численности, движении, структуре или грейдах.
          </p>
        )}
        {messages.map((message) => (
          <article key={message.id} className={styles.message} data-role={message.role}>
            <header>
              {message.role === 'assistant' && <img alt="" src={sparkle} />}
              {message.role === 'user' ? 'Вы' : 'Metron'}
            </header>
            {message.role === 'assistant' ? (
              <MarkdownText content={message.text} />
            ) : (
              <p style={{ whiteSpace: 'pre-wrap' }}>{message.text}</p>
            )}
          </article>
        ))}
        {isStreaming && (
          <article className={styles.message} data-role="assistant" aria-live="polite">
            <header>
              <img alt="" src={sparkle} />
              Metron
            </header>
            <p style={{ whiteSpace: 'pre-wrap' }}>
              {streamingAnswer || (activeTool ? `Выполняю инструмент: ${activeTool}…` : 'Анализирую запрос…')}
            </p>
            <Button variant="secondary" size="compact" onClick={onCancel}>
              Остановить
            </Button>
          </article>
        )}
        {!isStreaming && hasSql && (
          <div className={styles.updated}><img alt="" src={check} />SQL готов</div>
        )}
      </div>
      <ChatComposer white={white} disabled={isStreaming || loadingHistory} onSend={onSend} />
    </aside>
  );
}

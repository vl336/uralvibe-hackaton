import { useEffect, useRef } from 'react';
import type { ChatMessage } from '@/entities/analytics';
import { ActionMenu } from '@/shared/ui/action-menu/ActionMenu';
import { Button } from '@/shared/ui/button/Button';
import { IconButton } from '@/shared/ui/icon-button/IconButton';
import { MarkdownText } from '@/shared/ui/markdown-text/MarkdownText';
import check from '@/shared/assets/icons/check.svg';
import { ChatSparkle } from '../chat-sparkle/ChatSparkle';
import { ChatComposer } from '../chat-composer/ChatComposer';
import styles from './ChatPanel.module.css';

const SUGGESTED_PROMPTS = [
  'Численность по подразделениям',
  'Текучесть за последний квартал',
  'Распределение по грейдам',
] as const;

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
  onNewChat?: () => void;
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
  const lastMessage = messages.at(-1);
  const busy = loadingHistory || isStreaming;
  const options = !busy && lastMessage?.role === 'assistant' && lastMessage.needsClarification
    ? lastMessage.clarificationOptions ?? []
    : [];

  function chooseOption(option: string) {
    log.current?.focus({ preventScroll: true });
    onSend(option);
  }

  useEffect(() => {
    if (log.current) log.current.scrollTop = log.current.scrollHeight;
  }, [lastMessage, busy, streamingAnswer]);

  const subtitle = isStreaming
    ? (activeTool ? `Выполняет: ${activeTool}` : 'Формирует ответ…')
    : loadingHistory
      ? 'Загрузка диалога…'
      : 'AI-ассистент Metron';

  return (
    <aside className={styles.panel} aria-labelledby="workspace-chat-heading" id="workspace-chat">
      <header className={styles.header}>
        <div className={styles.headerBadge} aria-hidden="true">
          <ChatSparkle active={isStreaming} size={16} />
        </div>
        <div className={styles.headerTitle}>
          <h2 id="workspace-chat-heading" title={title}>{title}</h2>
          <p className={styles.subtitle}>{subtitle}</p>
        </div>
        <div className={styles.headerActions}>
          {onNewChat && <ActionMenu
            label="Действия чата"
            compact
            align="end"
            items={[
              { id: 'new', label: 'Новый чат', onSelect: onNewChat },
              { id: 'close', label: 'Закрыть чат', onSelect: onClose },
            ]}
          />}
          <IconButton icon="close" aria-label="Закрыть чат" onClick={onClose} />
        </div>
      </header>
      <div className={styles.log} ref={log} role="log" aria-label="Сообщения чата" tabIndex={0}>
        {loadingHistory && (
          <div className={styles.emptyState}>
            <div className={styles.emptyEmblem} aria-hidden="true">
              <ChatSparkle active size={22} />
            </div>
            <p className={styles.emptyText}>Загрузка истории диалога…</p>
          </div>
        )}
        {!loadingHistory && messages.length === 0 && !isStreaming && (
          <div className={styles.emptyState}>
            <div className={styles.emptyEmblem} aria-hidden="true">
              <ChatSparkle size={22} />
            </div>
            <h3 className={styles.emptyHeading}>Чем помочь с аналитикой?</h3>
            <p className={styles.emptyText}>
              Спросите о численности, движении кадров, структуре или грейдах.
            </p>
            <div className={styles.suggestions} role="group" aria-label="Примеры запросов">
              {SUGGESTED_PROMPTS.map((prompt) => (
                <button
                  key={prompt}
                  type="button"
                  className={styles.suggestionChip}
                  onClick={() => onSend(prompt)}
                >
                  {prompt}
                </button>
              ))}
            </div>
          </div>
        )}
        {messages.map((message) => (
          <article key={message.id} className={styles.message} data-role={message.role}>
            {message.role === 'assistant' ? (
              <header className={styles.assistantHeader}>
                <ChatSparkle />
                <span>Metron</span>
              </header>
            ) : (
              <span className={styles.srOnly}>Вы</span>
            )}
            <div className={styles.messageBody}>
              {message.failed ? <p role="alert">{message.text}</p> : message.role === 'assistant' ? (
                <MarkdownText content={message.text} compact />
              ) : (
                <p className={styles.userText}>{message.text}</p>
              )}
            </div>
            {message === lastMessage && options.length > 0 && (
              <div className={styles.options} role="group" aria-label="Варианты ответа">
                {options.map((option) => (
                  <Button key={option} variant="secondary" size="compact" onClick={() => chooseOption(option)}>
                    {option}
                  </Button>
                ))}
              </div>
            )}
          </article>
        ))}
        {isStreaming && (
          <article className={styles.message} data-role="assistant" aria-live="polite">
            <header className={styles.assistantHeader}>
              <ChatSparkle active />
              <span>Metron</span>
            </header>
            <div className={styles.messageBody}>
              {streamingAnswer ? (
                <MarkdownText content={streamingAnswer} compact />
              ) : (
                <div className={styles.thinking}>
                  <span className={styles.thinkingDots} aria-hidden="true">
                    <span />
                    <span />
                    <span />
                  </span>
                  <span>{activeTool ? `Выполняю инструмент: ${activeTool}…` : 'Анализирую запрос…'}</span>
                </div>
              )}
            </div>
          </article>
        )}
        {!isStreaming && hasSql && lastMessage?.role === 'assistant'
          && !lastMessage.failed && !lastMessage.needsClarification && Boolean(lastMessage.executedSql?.length) && (
          <div className={styles.updated}>
            <img alt="" src={check} />
            <span>SQL готов</span>
          </div>
        )}
      </div>
      <div className={styles.composerWrap}>
        <ChatComposer
          white={white}
          disabled={loadingHistory}
          isStreaming={isStreaming}
          onSend={onSend}
          onCancel={onCancel}
        />
      </div>
    </aside>
  );
}

import { useEffect, useRef } from 'react';
import { ActionMenu } from '@/shared/ui/action-menu/ActionMenu';
import { IconButton } from '@/shared/ui/icon-button/IconButton';
import check from '../../assets/check.svg';
import sparkle from '../../assets/sparkle.svg';
import type { Message } from '../../model/demo-report';
import { ChatComposer } from '../chat-composer/ChatComposer';
import styles from './ChatPanel.module.css';

type Props = {
  title: string;
  white: boolean;
  hasResult: boolean;
  messages: readonly Message[];
  onSend: (text: string) => void;
  onReset: () => void;
  onClose: () => void;
};

export function ChatPanel({ title, white, hasResult, messages, onSend, onReset, onClose }: Props) {
  const log = useRef<HTMLDivElement>(null);
  const previousCount = useRef(messages.length);

  useEffect(() => {
    if (log.current && messages.length > previousCount.current) {
      log.current.scrollTop = log.current.scrollHeight;
    }
    previousCount.current = messages.length;
  }, [messages.length]);

  return (
    <aside className={styles.panel} aria-labelledby="workspace-chat-heading" id="workspace-chat">
      <header className={styles.header}>
        <h2 id="workspace-chat-heading">{title}</h2>
        <ActionMenu label="Действия чата" compact items={[
          { id: 'reset', label: 'Восстановить пример чата', onSelect: onReset },
          { id: 'close', label: 'Закрыть чат', onSelect: onClose },
        ]} />
        <IconButton icon="close" aria-label="Закрыть чат" onClick={onClose} />
      </header>
      <div className={styles.log} ref={log} role="log" aria-label="Сообщения чата" tabIndex={0}>
        {messages.map((message, index) => (
          <article key={index} className={styles.message} data-role={message.role}>
            <header>
              {message.role === 'assistant' && <img alt="" src={sparkle} />}
              {message.role === 'user' ? 'Вы' : 'Metron'}
            </header>
            <p>{message.text}</p>
          </article>
        ))}
        {hasResult && <div className={styles.updated}><img alt="" src={check} />SQL обновлён</div>}
      </div>
      <ChatComposer white={white} onSend={onSend} />
    </aside>
  );
}

import { useCallback, useEffect, useState } from 'react';
import type { CompletedAnalyticsResult } from '@/entities/analytics';
import type { DashboardSource, DashboardWidget } from '@/entities/dashboard';
import { ChatPanel, useWorkspaceChat } from '@/widgets/analytics-chat';
import { SourceLibrary } from '../source-library/SourceLibrary';
import styles from './BuilderSidebar.module.css';

type Props = {
  conversationId: string;
  library: DashboardSource[];
  widgets: DashboardWidget[];
  white: boolean;
  onAdd: (source: DashboardSource) => void;
  onDrag: (source?: DashboardSource) => void;
  onNotice: (message: string) => void;
  onReload: (signal: AbortSignal) => Promise<void>;
};

export function BuilderSidebar({ conversationId, library, widgets, white, onAdd, onDrag, onNotice, onReload }: Props) {
  const [active, setActive] = useState(false);
  const [started, setStarted] = useState(false);
  const completed = useCallback(async (result: CompletedAnalyticsResult, signal: AbortSignal) => {
    if (result.needsClarification) return;
    await onReload(signal);
    if (!signal.aborted) onNotice('Библиотека виджетов обновлена.');
  }, [onReload, onNotice]);

  const chat = useWorkspaceChat({ conversationId, onCompleted: completed, onNotice });
  const { loadHistory } = chat;

  useEffect(() => {
    if (!started) return;
    const controller = new AbortController();
    void loadHistory(conversationId, controller.signal);
    return () => controller.abort();
  }, [conversationId, started, loadHistory]);

  return <aside className={styles.sidebar} aria-label="Диалог и виджеты">
    <div className={styles.tabs}>
      <button aria-pressed={!active} onClick={() => setActive(false)}>Виджеты <span>{library.length}</span></button>
      <button aria-pressed={active} onClick={() => { setStarted(true); setActive(true); }}>Чат</button>
    </div>
    <div hidden={active} className={styles.body}>
      <SourceLibrary library={library} widgets={widgets} onAdd={onAdd} onDrag={onDrag} />
    </div>
    {started && <div hidden={!active} className={styles.chat}>
      <ChatPanel title="Продолжить диалог" white={white} messages={chat.messages}
        isStreaming={chat.isStreaming} streamingAnswer={chat.streamingAnswer} activeTool={chat.activeTool}
        loadingHistory={chat.loadingHistory} hasSql={false} onSend={text => void chat.sendMessage(text)}
        onCancel={chat.cancelStream} onClose={() => setActive(false)} />
    </div>}
  </aside>;
}

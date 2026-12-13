import { useState, type ComponentType } from 'react';
import type { DashboardSource, DashboardWidget } from '@/entities/dashboard';
import { SourceLibrary } from '../source-library/SourceLibrary';
import styles from './BuilderSidebar.module.css';

export type DashboardChatProps = {
  conversationId: string;
  white: boolean;
  onClose: () => void;
  onNotice: (message: string) => void;
  onReload: (signal: AbortSignal) => Promise<void>;
};

type Props = Omit<DashboardChatProps, 'onClose'> & {
  Chat?: ComponentType<DashboardChatProps>;
  library: DashboardSource[];
  widgets: DashboardWidget[];
  onAdd: (source: DashboardSource) => void;
  onDrag: (source?: DashboardSource) => void;
};

export function BuilderSidebar({ Chat, library, widgets, onAdd, onDrag, ...chat }: Props) {
  const [active, setActive] = useState(false);
  const [started, setStarted] = useState(false);

  return <aside className={styles.sidebar} aria-label="Диалог и виджеты">
    <div className={styles.tabs}>
      {Chat ? <>
        <button aria-pressed={!active} onClick={() => setActive(false)}>Виджеты <span>{library.length}</span></button>
        <button aria-pressed={active} onClick={() => { setStarted(true); setActive(true); }}>Чат</button>
      </> : <h3>Виджеты диалога <span>{library.length}</span></h3>}
    </div>
    <div hidden={active} className={styles.body}>
      <SourceLibrary library={library} widgets={widgets} onAdd={onAdd} onDrag={onDrag} />
    </div>
    {started && Chat && <div hidden={!active} className={styles.chat}>
      <Chat {...chat} onClose={() => setActive(false)} />
    </div>}
  </aside>;
}

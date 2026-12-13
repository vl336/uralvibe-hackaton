import { lazy, Suspense } from 'react';
import { Button } from '@/shared/ui/button/Button';
import type { useWorkspace } from '../../model/use-workspace';
import styles from './DashboardTab.module.css';

const ConversationDashboards = lazy(() => import('../conversation-dashboards/ConversationDashboards'));

type Props = {
  workspace: Pick<ReturnType<typeof useWorkspace>, 'conversationId' | 'messages' | 'dashboardId' | 'dashboardShare'
    | 'white' | 'loadingHistory' | 'canEdit' | 'saveDashboard'>;
  active: boolean;
  onDirtyChange: (dirty: boolean) => void;
  onOpenChat?: () => void;
};

export function DashboardTab({ workspace, active, onDirtyChange, onOpenChat }: Props) {
  const { conversationId, dashboardId, dashboardShare, white, messages } = workspace;
  const linked = dashboardId && dashboardId !== 'new';
  const lastAnswer = [...messages].reverse().find(message => message.role === 'assistant' && !message.needsClarification && !message.failed);

  if (!linked && (!workspace.canEdit || !lastAnswer)) {
    return <div className={styles.empty}>
      {workspace.loadingHistory ? 'Загружаем диалог…' : !workspace.canEdit
        ? 'Откройте свой диалог, чтобы работать с дашбордами.'
        : <>
            <p>Получите ответ агента в этом чате, чтобы собрать дашборд.</p>
            {onOpenChat && <Button size="compact" onClick={onOpenChat}>Задать вопрос</Button>}
          </>}
    </div>;
  }

  return <Suspense fallback={<div className={styles.empty}>Открываем конструктор…</div>}>
    <ConversationDashboards conversationId={conversationId} dashboardId={dashboardId} share={dashboardShare}
      persist={linked ? undefined : workspace.saveDashboard}
      white={white} resultId={lastAnswer?.resultId} active={active} onDirtyChange={onDirtyChange} />
  </Suspense>;
}

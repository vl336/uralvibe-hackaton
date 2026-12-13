import { useState } from 'react';
import type { ReportView } from '../../model/use-workspace';

export type WorkspaceTab = ReportView | 'dashboards';

export function useWorkspaceTabs(conversationId: string, view: ReportView, setView: (view: ReportView) => void, openDashboard: boolean) {
  const [dashboardChat, setDashboardChat] = useState(openDashboard ? conversationId : undefined);
  const [showDashboards, setShowDashboards] = useState(openDashboard);
  const [reportChatOpen, setReportChatOpen] = useState(true);
  const [dashboardChatOpen, setDashboardChatOpen] = useState(false);
  const [dirty, setDirty] = useState(false);
  const mounted = dashboardChat === conversationId;
  const active = mounted && showDashboards;

  function select(tab: WorkspaceTab) {
    setShowDashboards(tab === 'dashboards');
    if (tab === 'dashboards') setDashboardChat(conversationId);
    else setView(tab);
  }

  return {
    active,
    mounted,
    select,
    tab: active ? 'dashboards' as const : view,
    chatOpen: active ? dashboardChatOpen : reportChatOpen,
    setChatOpen: active ? setDashboardChatOpen : setReportChatOpen,
    setDirty,
    confirmNewChat: () => !dirty || window.confirm('Начать новый чат без сохранения дашборда?'),
  };
}

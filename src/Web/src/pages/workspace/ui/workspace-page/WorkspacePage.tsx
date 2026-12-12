import { useEffect, useRef, useState } from 'react';
import { useLocation, useNavigate } from 'react-router';
import { listConversations } from '@/entities/analytics';
import { useAuth } from '@/features/auth';
import grain from '@/shared/styles/page-grain.module.css';
import { Button } from '@/shared/ui/button/Button';
import { TextField } from '@/shared/ui/text-field/TextField';
import { SectionSidebar } from '@/widgets/app-section-layout';
import { useWorkspace } from '../../model/use-workspace';
import { ChatPanel } from '../chat-panel/ChatPanel';
import { ConversationHistory, type WorkspaceConversation } from '../conversation-history/ConversationHistory';
import { ReportParameters } from '../report-parameters/ReportParameters';
import { ReportResult } from '../report-result/ReportResult';
import { ReportToolbar } from '../report-toolbar/ReportToolbar';
import { WorkspaceHeader } from '../workspace-header/WorkspaceHeader';
import styles from './WorkspacePage.module.css';

const dateFormatter = new Intl.DateTimeFormat('ru-RU', {
  day: 'numeric',
  month: 'short',
  hour: '2-digit',
  minute: '2-digit',
});

export function WorkspacePage() {
  const { user, getAccessToken, logout } = useAuth();
  const workspace = useWorkspace();
  const { hash, pathname, search } = useLocation();
  const navigate = useNavigate();

  const [parametersOpen, setParametersOpen] = useState(true);
  const [chatOpen, setChatOpen] = useState(true);
  const [recentDialogs, setRecentDialogs] = useState<WorkspaceConversation[]>([]);

  const saveDialog = useRef<HTMLDialogElement>(null);
  const historyLink = useRef<HTMLAnchorElement>(null);
  const chatOpenButton = useRef<HTMLButtonElement>(null);
  const chatRegion = useRef<HTMLDivElement>(null);
  const shareAfterSave = useRef(false);

  const historyOpen = hash === '#workspace-dialogs';
  const settingsHref = workspace.white ? '/settings?theme=white' : '/settings';
  const hasResult = workspace.rawRows.length > 0 || Boolean(workspace.executedSql);

  useEffect(() => {
    if (hash === '#workspace-chat' || hash === '#workspace-report') {
      document.getElementById(hash.slice(1))?.scrollIntoView({ block: 'nearest' });
    }
  }, [hash]);

  useEffect(() => {
    if (!historyOpen) return;
    const controller = new AbortController();
    void (async () => {
      try {
        const token = await getAccessToken();
        if (!token) return;
        const items = await listConversations(token, { limit: 20, signal: controller.signal });
        if (!controller.signal.aborted) {
          setRecentDialogs(
            items.map((item) => {
              const dt = new Date(item.updatedAt);
              return {
                id: item.conversationId,
                title: item.firstQuestion,
                updatedLabel: Number.isNaN(dt.getTime()) ? '' : dateFormatter.format(dt),
              };
            }),
          );
        }
      } catch {
        // Ignore transient history fetch errors in drawer.
      }
    })();
    return () => controller.abort();
  }, [getAccessToken, historyOpen]);

  async function copy(text: string, success: string) {
    try {
      await navigator.clipboard.writeText(text);
      workspace.setNotice(success);
    } catch {
      workspace.setNotice('Не удалось скопировать в буфер обмена.');
    }
  }

  function openSave(shareWhenSaved: boolean) {
    shareAfterSave.current = shareWhenSaved;
    saveDialog.current?.showModal();
  }

  function shareCurrentReport() {
    const shareTarget = workspace.report?.shareUrl
      ? new URL(workspace.report.shareUrl, window.location.origin).toString()
      : window.location.href;
    void copy(shareTarget, 'Ссылка на отчёт скопирована.');
  }

  function closeHistory(restoreFocus: boolean) {
    void navigate({ pathname, search }, { replace: true });
    if (restoreFocus) historyLink.current?.focus({ preventScroll: true });
  }

  function openChat() {
    setChatOpen(true);
    requestAnimationFrame(() => chatRegion.current?.querySelector('textarea')?.focus());
  }

  function closeChat() {
    setChatOpen(false);
    requestAnimationFrame(() => chatOpenButton.current?.focus());
  }

  return (
    <div className={`${styles.shell} ${grain.grain}`}>
      <SectionSidebar
        section="workspace"
        white={workspace.white}
        role={user?.role ?? 'MEMBER'}
        dialogs={{ open: historyOpen, linkRef: historyLink }}
      />
      <div className={styles.workArea}>
        <main className={styles.workspace} data-parameters={hasResult && parametersOpen} data-chat={chatOpen}>
          <div className={styles.header}>
            <WorkspaceHeader
              title={workspace.title}
              saved={workspace.saved}
              hasReport={Boolean(workspace.report)}
              isSaving={workspace.isSaving}
              white={workspace.white}
              onOpenChat={chatOpen ? undefined : openChat}
              chatButtonRef={chatOpenButton}
              onSave={() => openSave(false)}
              onShare={() => (workspace.saved ? shareCurrentReport() : openSave(true))}
              onExport={workspace.exportFile}
              onTheme={workspace.toggleTheme}
              onProfile={() => void navigate(settingsHref)}
              onLogout={() => void logout()}
              onNotifications={() => workspace.setNotice('Новых уведомлений нет.')}
            />
          </div>
          <div className={styles.toolbar}>
            <ReportToolbar
              parametersOpen={parametersOpen}
              view={workspace.view}
              canRefresh={Boolean(workspace.report?.id)}
              isRefreshing={workspace.isRefreshing}
              onToggleParameters={() => setParametersOpen((open) => !open)}
              onView={workspace.setView}
              onRefresh={() => void workspace.refreshCurrentReport()}
            />
          </div>
          <div className={styles.parameters} hidden={!parametersOpen}>
            <ReportParameters
              allColumns={workspace.allColumns}
              visibleColumns={workspace.visibleColumns}
              filterColumn={workspace.filterColumn}
              filterValue={workspace.filterValue}
              onFilter={workspace.setFilter}
              onColumns={workspace.setVisibleColumns}
            />
          </div>
          <div className={styles.result} id="workspace-report">
            <ReportResult
              view={workspace.view}
              rows={workspace.filteredRows}
              totalRowsCount={workspace.rawRows.length}
              visibleColumns={workspace.visibleColumns}
              chartSpec={workspace.activeChartSpec}
              answerText={workspace.answerText}
              executedSql={workspace.executedSql}
              truncated={workspace.truncated}
              onCopySql={() => void copy(workspace.executedSql, 'SQL скопирован.')}
            />
          </div>
          <div className={styles.chat} ref={chatRegion} hidden={!chatOpen}>
            <ChatPanel
              title={workspace.title}
              white={workspace.white}
              messages={workspace.messages}
              isStreaming={workspace.isStreaming}
              streamingAnswer={workspace.streamingAnswer}
              activeTool={workspace.activeTool}
              loadingHistory={workspace.loadingHistory}
              hasSql={Boolean(workspace.executedSql)}
              onSend={(text) => void workspace.sendMessage(text)}
              onCancel={workspace.cancelStream}
              onNewChat={workspace.startNewChat}
              onClose={closeChat}
            />
          </div>
        </main>
        {historyOpen && (
          <ConversationHistory
            conversations={recentDialogs}
            activeId={workspace.conversationId}
            onClose={() => closeHistory(true)}
            onCreate={() => {
              workspace.startNewChat();
              closeHistory(false);
              openChat();
            }}
            onSelect={(id) => {
              const themeParam = workspace.white ? '&theme=white' : '';
              void navigate(`/workspace?conversationId=${encodeURIComponent(id)}${themeParam}`);
              closeHistory(false);
              openChat();
            }}
          />
        )}
      </div>
      <dialog
        ref={saveDialog}
        className={styles.dialog}
        aria-labelledby="save-report-title"
        onClose={() => {
          shareAfterSave.current = false;
        }}
      >
        <form
          onSubmit={async (event) => {
            event.preventDefault();
            const value = new FormData(event.currentTarget).get('title');
            if (typeof value !== 'string' || !value.trim()) return;
            const share = shareAfterSave.current;
            const ok = await workspace.saveReport(value.trim());
            if (ok) {
              saveDialog.current?.close();
              if (share) {
                shareCurrentReport();
              }
            }
          }}
        >
          <h2 id="save-report-title">Сохранить отчёт</h2>
          <TextField
            name="title"
            label="Название отчёта"
            key={workspace.title}
            defaultValue={workspace.title}
            required
            maxLength={120}
          />
          <div className={styles.dialogActions}>
            <Button variant="secondary" size="compact" onClick={() => saveDialog.current?.close()}>
              Отмена
            </Button>
            <Button type="submit" size="compact" disabled={workspace.isSaving}>
              {workspace.isSaving ? 'Сохранение…' : 'Сохранить'}
            </Button>
          </div>
        </form>
      </dialog>
      <div className={styles.status} data-visible={Boolean(workspace.notice)}>
        <span role="status">{workspace.notice}</span>
        {workspace.notice && (
          <button type="button" aria-label="Закрыть уведомление" onClick={() => workspace.setNotice('')}>
            ×
          </button>
        )}
      </div>
    </div>
  );
}

import { useRef, useState } from 'react';
import { useAuth } from '@/features/auth';
import grain from '@/shared/styles/page-grain.module.css';
import { Button } from '@/shared/ui/button/Button';
import { TextField } from '@/shared/ui/text-field/TextField';
import { useWorkspace } from '../../model/use-workspace';
import { ChatPanel } from '../chat-panel/ChatPanel';
import { ReportParameters } from '../report-parameters/ReportParameters';
import { ReportResult } from '../report-result/ReportResult';
import { ReportToolbar } from '../report-toolbar/ReportToolbar';
import { WorkspaceHeader } from '../workspace-header/WorkspaceHeader';
import { WorkspaceSidebar } from '../workspace-sidebar/WorkspaceSidebar';
import styles from './WorkspacePage.module.css';

function getInitials(name?: string | null): string {
  if (!name) return 'МТ';
  const parts = name.trim().split(/\s+/).filter(Boolean);
  if (parts.length === 0) return 'МТ';
  if (parts.length === 1) return parts[0].slice(0, 2).toUpperCase();
  return `${parts[0][0]}${parts[1][0]}`.toUpperCase();
}

export function WorkspacePage() {
  const { user, logout } = useAuth();
  const workspace = useWorkspace();
  const [parametersOpen, setParametersOpen] = useState(true);
  const [chatOpen, setChatOpen] = useState(true);
  const saveDialog = useRef<HTMLDialogElement>(null);
  const shareAfterSave = useRef(false);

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

  function toggleChat() {
    setChatOpen((open) => !open);
  }

  function closeChat() {
    setChatOpen(false);
    document.querySelector<HTMLButtonElement>('[aria-controls="workspace-chat"]')?.focus();
  }

  return (
    <div className={`${styles.shell} ${grain.grain}`}>
      <WorkspaceSidebar
        white={workspace.white}
        chatOpen={chatOpen}
        onToggleChat={toggleChat}
        onReport={() => workspace.setView('table')}
        onTheme={workspace.toggleTheme}
      />
      <main className={styles.workspace} data-parameters={parametersOpen} data-chat={chatOpen}>
        <div className={styles.header}>
          <WorkspaceHeader
            title={workspace.title}
            saved={workspace.saved}
            hasReport={Boolean(workspace.report)}
            isSaving={workspace.isSaving}
            white={workspace.white}
            userInitials={getInitials(user?.name)}
            onSave={() => openSave(false)}
            onShare={() => (workspace.saved ? shareCurrentReport() : openSave(true))}
            onExport={workspace.exportFile}
            onTheme={workspace.toggleTheme}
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
        <div className={styles.result}>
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
        <div className={styles.chat} hidden={!chatOpen}>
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

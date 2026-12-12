import { useEffect, useRef, useState, type CSSProperties } from 'react';
import { useLocation } from 'react-router';
import { useAuth } from '@/features/auth';
import grain from '@/shared/styles/page-grain.module.css';
import { Button } from '@/shared/ui/button/Button';
import { TextField } from '@/shared/ui/text-field/TextField';
import { SectionSidebar } from '@/widgets/app-section-layout';
import { useWorkspace } from '../../model/use-workspace';
import { ChatPanel } from '../chat-panel/ChatPanel';
import { ChatResizeHandle } from '../chat-resize-handle/ChatResizeHandle';
import { ReportParameters } from '../report-parameters/ReportParameters';
import { ReportResult } from '../report-result/ReportResult';
import { ReportToolbar } from '../report-toolbar/ReportToolbar';
import { WorkspaceHeader } from '../workspace-header/WorkspaceHeader';
import styles from './WorkspacePage.module.css';
import { useChatWidth } from './use-chat-width';

export function WorkspacePage() {
  const { user } = useAuth();
  const workspace = useWorkspace();
  const { hash } = useLocation();

  const [parametersOpen, setParametersOpen] = useState(true);
  const [chatOpen, setChatOpen] = useState(true);
  const saveDialog = useRef<HTMLDialogElement>(null);
  const chatOpenButton = useRef<HTMLButtonElement>(null);
  const chatRegion = useRef<HTMLDivElement>(null);
  const workspaceRegion = useRef<HTMLElement>(null);
  const shareAfterSave = useRef(false);

  const hasResult = workspace.rawRows.length > 0 || Boolean(workspace.executedSql);
  const parametersVisible = hasResult && parametersOpen;
  const chatSize = useChatWidth(workspaceRegion, parametersVisible);
  const workspaceStyle: CSSProperties & { '--chat-width': string } = { '--chat-width': `${chatSize.width}px` };

  useEffect(() => {
    if (hash === '#workspace-chat' || hash === '#workspace-report') {
      document.getElementById(hash.slice(1))?.scrollIntoView({ block: 'nearest' });
    }
  }, [hash]);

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
      />
      <div className={styles.workArea}>
        <main
          ref={workspaceRegion}
          className={styles.workspace}
          style={workspaceStyle}
          data-parameters={parametersVisible}
          data-chat={chatOpen}
        >
          <div className={styles.header}>
            <WorkspaceHeader
              title={workspace.title}
              report={workspace.report}
              isSaving={workspace.isSaving}
              isUpdatingFavorite={workspace.isUpdatingFavorite}
              onToggleFavorite={() => void workspace.toggleFavorite()}
              onOpenChat={chatOpen ? undefined : openChat}
              chatButtonRef={chatOpenButton}
              onNotifications={() => workspace.setNotice('Новых уведомлений нет.')}
            />
          </div>
          <div className={styles.toolbar}>
            <ReportToolbar
              parametersOpen={parametersOpen}
              view={workspace.view}
              canRefresh={workspace.report?.capabilities?.canRefresh ?? Boolean(workspace.report?.id)}
              isRefreshing={workspace.isRefreshing}
              canSave={workspace.report?.capabilities?.canEdit !== false}
              saved={workspace.saved}
              isSaving={workspace.isSaving}
              isUpdatingFavorite={workspace.isUpdatingFavorite}
              onToggleParameters={() => setParametersOpen((open) => !open)}
              onView={workspace.setView}
              onRefresh={() => void workspace.refreshCurrentReport()}
              onSave={() => openSave(false)}
              onShare={() => (workspace.saved ? shareCurrentReport() : openSave(true))}
              onExport={workspace.exportFile}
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
            {chatOpen && chatSize.maxWidth > chatSize.minWidth && (
              <ChatResizeHandle
                width={chatSize.width}
                minWidth={chatSize.minWidth}
                maxWidth={chatSize.maxWidth}
                onResize={chatSize.setWidth}
                onResizeEnd={chatSize.rememberWidth}
              />
            )}
            <ChatPanel
              title={workspace.conversationTitle ?? workspace.title}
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

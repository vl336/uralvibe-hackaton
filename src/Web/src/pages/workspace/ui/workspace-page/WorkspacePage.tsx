import { useEffect, useRef, useState, type CSSProperties } from 'react';
import { useLocation, useNavigate } from 'react-router';
import { getUserRoleLabel } from '@/entities/user';
import { useAuth } from '@/features/auth';
import { DeleteReportDialog } from '@/features/delete-report';
import { ApiError } from '@/shared/api';
import grain from '@/shared/styles/page-grain.module.css';
import { Button } from '@/shared/ui/button/Button';
import { TextField } from '@/shared/ui/text-field/TextField';
import { SectionSidebar } from '@/widgets/app-section-layout';
import { useWorkspace } from '../../model/use-workspace';
import { ChatPanel } from '@/widgets/analytics-chat';
import { DashboardTab } from '../dashboard-tab/DashboardTab';
import { ChatResizeHandle } from '../chat-resize-handle/ChatResizeHandle';
import { ReportParameters } from '../report-parameters/ReportParameters';
import { ReportResult } from '../report-result/ReportResult';
import { ReportToolbar } from '../report-toolbar/ReportToolbar';
import { WorkspaceHeader } from '../workspace-header/WorkspaceHeader';
import styles from './WorkspacePage.module.css';
import { useChatWidth } from './use-chat-width';
import { useWorkspaceTabs } from './use-workspace-tabs';

export function WorkspacePage() {
  const { user, getAccessToken } = useAuth();
  const navigate = useNavigate();
  const [deletingId, setDeletingId] = useState<string | null>(null);
  const [reportTitle, setReportTitle] = useState('');
  const workspace = useWorkspace();
  const tabs = useWorkspaceTabs(workspace.conversationId, workspace.view, workspace.setView, Boolean(workspace.dashboardId));
  const linked = Boolean(workspace.dashboardId && workspace.dashboardId !== 'new');
  const { chatOpen, setChatOpen } = tabs;
  const { hash } = useLocation();

  const [parametersOverride, setParametersOverride] = useState<boolean | null>(null);
  const [shareUrl, setShareUrl] = useState('');
  const [isShareBusy, setIsShareBusy] = useState(false);
  const saveDialog = useRef<HTMLDialogElement>(null);
  const shareDialog = useRef<HTMLDialogElement>(null);
  const chatOpenButton = useRef<HTMLButtonElement>(null);
  const chatRegion = useRef<HTMLDivElement>(null);
  const workspaceRegion = useRef<HTMLElement>(null);
  const shareAfterSave = useRef(false);

  const hasResult = workspace.rawRows.length > 0 || Boolean(workspace.executedSql) || workspace.charts.length > 0;
  const parametersOpen = parametersOverride ?? (workspace.view !== 'chart' || workspace.charts.length < 2);
  const parametersVisible = !tabs.active && hasResult && parametersOpen;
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
    setReportTitle(workspace.title);
    saveDialog.current?.showModal();
  }

  async function shareCurrentReport() {
    if (isShareBusy) return;
    setIsShareBusy(true);
    try {
      const link = await workspace.createShareLink();
      if (!link) return;
      const fullUrl = new URL(link.shareUrl, window.location.origin).toString();
      setShareUrl(fullUrl);
      shareDialog.current?.showModal();
      await copy(fullUrl, 'Ссылка на отчёт скопирована.');
    } catch (err) {
      workspace.setNotice(err instanceof ApiError ? err.message : 'Не удалось создать ссылку на отчёт.');
    } finally {
      setIsShareBusy(false);
    }
  }

  async function revokeCurrentShareLink() {
    if (isShareBusy) return;
    setIsShareBusy(true);
    try {
      const ok = await workspace.revokeShareLink();
      if (!ok) return;
      setShareUrl('');
      shareDialog.current?.close();
      workspace.setNotice('Доступ по ссылке отозван.');
    } catch (err) {
      workspace.setNotice(err instanceof ApiError ? err.message : 'Не удалось отозвать ссылку.');
    } finally {
      setIsShareBusy(false);
    }
  }

  function openChat() {
    setChatOpen(true);
    requestAnimationFrame(() => chatRegion.current?.querySelector('textarea')?.focus());
  }

  function closeChat() {
    setChatOpen(false);
    requestAnimationFrame(() => chatOpenButton.current?.focus());
  }

  if (workspace.loadError) return (
    <main className={styles.loadError} role="alert">
      <h1>Не удалось открыть отчёт</h1>
      <p>{workspace.loadError}</p>
      <Button size="compact" onClick={() => void navigate(workspace.white ? '/reports?theme=white' : '/reports')}>
        К списку отчётов
      </Button>
    </main>
  );

  return (
    <div className={`${styles.shell} ${grain.grain}`}>
      <SectionSidebar
        section="workspace"
        white={workspace.white}
        role={user ? getUserRoleLabel(user.role) : ''}
      />
      <div className={styles.workArea}>
        <main
          ref={workspaceRegion}
          className={styles.workspace}
          style={workspaceStyle}
          data-parameters={parametersVisible}
          data-chat={chatOpen}
          data-dashboard={tabs.active}
        >
          <div className={styles.header}>
            <WorkspaceHeader
              title={tabs.active ? workspace.conversationTitle ?? workspace.title : workspace.title}
              dashboardMode={tabs.active ? (linked ? 'link' : 'chat') : undefined}
              report={workspace.report}
              hasUnsavedChanges={workspace.hasUnsavedChanges}
              isSaving={workspace.isSaving}
              isUpdatingFavorite={workspace.isUpdatingFavorite}
              onToggleFavorite={() => void workspace.toggleFavorite()}
              onOpenChat={chatOpen || (tabs.active && linked) ? undefined : openChat}
              chatButtonRef={chatOpenButton}
              onSave={() => (workspace.saved ? void workspace.saveReport() : openSave(false))}
              onDiscard={workspace.discardChanges}
              onDelete={() => setDeletingId(workspace.report?.id ?? null)}
              onRename={() => openSave(false)}
              onShare={() => (workspace.saved ? void shareCurrentReport() : openSave(true))}
              onExport={workspace.exportFile}
            />
          </div>
          <div className={styles.toolbar}>
            <ReportToolbar
              chartCount={workspace.charts.length}
              hasResult={hasResult}
              parametersOpen={parametersVisible}
              view={tabs.tab}
              canRefresh={workspace.canRefresh}
              isRefreshing={workspace.isRefreshing}
              onToggleParameters={() => setParametersOverride(!parametersVisible)}
              onView={tabs.select}
              onRefresh={() => void workspace.refreshCurrentReport()}
            />
          </div>
          <div className={styles.parameters} hidden={!parametersVisible}>
            <ReportParameters
              allColumns={workspace.allColumns}
              visibleColumns={workspace.visibleColumns}
              filterColumn={workspace.filterColumn}
              filterValue={workspace.filterValue}
              resetKey={workspace.parametersResetKey}
              onFilter={workspace.setFilter}
              onColumns={workspace.setVisibleColumns}
            />
          </div>
          {tabs.mounted && (
            <div className={styles.result} hidden={!tabs.active} aria-label="Дашборды диалога" role="region">
              <DashboardTab key={workspace.conversationId} workspace={workspace} active={tabs.active}
                onDirtyChange={tabs.setDirty} onOpenChat={chatOpen ? undefined : openChat} />
            </div>
          )}
          <div className={styles.result} id="workspace-report" hidden={tabs.active}>
            <ReportResult
              key={workspace.resultKey}
              view={workspace.view}
              rows={workspace.filteredRows}
              totalRowsCount={workspace.rawRows.length}
              visibleColumns={workspace.visibleColumns}
              charts={workspace.charts}
              chartViews={workspace.chartViews}
              onChartViewChange={workspace.setChartView}
              fullWidthChartIds={workspace.fullWidthChartIds}
              onLayoutChange={workspace.canEdit && !workspace.isSaving ? workspace.setChartLayout : undefined}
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
              onNewChat={() => { if (tabs.confirmNewChat()) workspace.startNewChat(); }}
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
            const ok = workspace.saved
              ? await workspace.renameReport(value.trim())
              : await workspace.saveReport(value.trim());
            if (ok) {
              saveDialog.current?.close();
              if (share) {
                void shareCurrentReport();
              }
            }
          }}
        >
          <h2 id="save-report-title">{workspace.saved ? 'Переименовать отчёт' : 'Сохранить отчёт'}</h2>
          <TextField
            name="title"
            label="Название отчёта"
            value={reportTitle}
            onChange={(event) => setReportTitle(event.target.value)}
            error={!reportTitle.trim() ? 'Введите название отчёта.' : undefined}
            required
            maxLength={120}
          />
          <div className={styles.dialogActions}>
            <Button variant="secondary" size="compact" onClick={() => saveDialog.current?.close()}>
              Отмена
            </Button>
            <Button type="submit" size="compact" disabled={workspace.isSaving || !reportTitle.trim()}>
              {workspace.isSaving ? 'Сохранение…' : 'Сохранить'}
            </Button>
          </div>
        </form>
      </dialog>
      <dialog
        ref={shareDialog}
        className={styles.dialog}
        aria-labelledby="share-report-title"
      >
        <div>
          <h2 id="share-report-title">Поделиться отчётом</h2>
          <TextField
            name="shareUrl"
            label="Ссылка для авторизованных пользователей"
            value={shareUrl}
            readOnly
            onFocus={(event) => event.currentTarget.select()}
          />
          <div className={styles.dialogActions}>
            <Button
              variant="secondary"
              size="compact"
              disabled={isShareBusy}
              onClick={() => void revokeCurrentShareLink()}
            >
              Отозвать ссылку
            </Button>
            <Button
              variant="secondary"
              size="compact"
              onClick={() => shareDialog.current?.close()}
            >
              Закрыть
            </Button>
            <Button
              size="compact"
              disabled={!shareUrl}
              onClick={() => void copy(shareUrl, 'Ссылка на отчёт скопирована.')}
            >
              Копировать
            </Button>
          </div>
        </div>
      </dialog>
      {workspace.report && deletingId === workspace.report.id && (
        <DeleteReportDialog report={workspace.report} getAccessToken={getAccessToken}
          onClose={() => setDeletingId(null)}
          onDeleted={() => void navigate(workspace.white ? '/reports?theme=white' : '/reports', { replace: true })} />
      )}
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

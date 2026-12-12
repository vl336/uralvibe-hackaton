import { useEffect, useRef, useState } from 'react';
import { useLocation, useNavigate, useSearchParams } from 'react-router';
import { downloadResultFile } from '@/features/export-result';
import grain from '@/shared/styles/page-grain.module.css';
import { Button } from '@/shared/ui/button/Button';
import { TextField } from '@/shared/ui/text-field/TextField';
import { SectionSidebar } from '@/widgets/app-section-layout';
import { allColumns, departments, reportSql, reportTitle, type ColumnId } from '../../model/demo-report';
import { useWorkspaceConversations } from '../../model/use-workspace-conversations';
import { ChatPanel } from '../chat-panel/ChatPanel';
import { ConversationHistory } from '../conversation-history/ConversationHistory';
import { ReportParameters } from '../report-parameters/ReportParameters';
import { ReportResult, type ReportView } from '../report-result/ReportResult';
import { ReportToolbar } from '../report-toolbar/ReportToolbar';
import { WorkspaceHeader } from '../workspace-header/WorkspaceHeader';
import styles from './WorkspacePage.module.css';

export function WorkspacePage() {
  const [params, setParams] = useSearchParams();
  const { hash, pathname, search } = useLocation();
  const navigate = useNavigate();
  const white = params.get('theme') === 'white';
  const settingsHref = white ? '/settings?theme=white' : '/settings';
  const [title, setTitle] = useState(reportTitle);
  const [saved, setSaved] = useState(false);
  const [department, setDepartment] = useState('');
  const [visibleColumns, setVisibleColumns] = useState<ColumnId[]>(allColumns);
  const [view, setView] = useState<ReportView>('table');
  const [parametersOpen, setParametersOpen] = useState(true);
  const [chatOpen, setChatOpen] = useState(true);
  const { conversations, active, selectConversation, createConversation, sendMessage, resetConversation } = useWorkspaceConversations();
  const conversationTitle = active.hasResult ? title : active.title;
  const historyOpen = hash === '#workspace-dialogs';
  const [notice, setNotice] = useState('');
  const saveDialog = useRef<HTMLDialogElement>(null);
  const historyLink = useRef<HTMLAnchorElement>(null);
  const chatOpenButton = useRef<HTMLButtonElement>(null);
  const chatRegion = useRef<HTMLDivElement>(null);
  const shareAfterSave = useRef(false);
  const rows = departments.filter((row) => department === '' || row.name === department);

  useEffect(() => {
    if (hash === '#workspace-chat' || hash === '#workspace-report') {
      document.getElementById(hash.slice(1))?.scrollIntoView({ block: 'nearest' });
    }
  }, [hash]);

  function toggleTheme() {
    setParams((current) => {
      const next = new URLSearchParams(current);
      next.set('theme', white ? 'paper' : 'white');
      return next;
    }, { replace: true });
  }

  async function copy(text: string, success: string) {
    try {
      await navigator.clipboard.writeText(text);
      setNotice(success);
    } catch {
      setNotice('Не удалось скопировать в буфер обмена.');
    }
  }

  function openSave(shareWhenSaved: boolean) {
    shareAfterSave.current = shareWhenSaved;
    saveDialog.current?.showModal();
  }

  function shareDemo() {
    void copy(window.location.href, 'Ссылка на пример отчёта скопирована.');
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

  function exportFile(format: 'csv' | 'sql') {
    const body = format === 'sql' ? reportSql : '\uFEFF' + [
      'Подразделение;Сотрудники;Доля',
      ...rows.map(({ name, headcount, share }) => `${name};${headcount};${share}%`),
    ].join('\r\n');
    const contentType = format === 'sql' ? 'text/plain' : 'text/csv';
    downloadResultFile(new Blob([body], { type: `${contentType};charset=utf-8` }), `metron-report.${format}`);
  }

  return (
    <div className={`${styles.shell} ${grain.grain}`}>
      <SectionSidebar
        section="workspace"
        white={white}
        role="HR-аналитик"
        dialogs={{ open: historyOpen, linkRef: historyLink }}
      />
      <div className={styles.workArea}>
        <main className={styles.workspace} data-parameters={active.hasResult && parametersOpen} data-chat={chatOpen}>
          <div className={styles.header}>
            <WorkspaceHeader title={conversationTitle} saved={saved} white={white}
              hasResult={active.hasResult} onOpenChat={chatOpen ? undefined : openChat} chatButtonRef={chatOpenButton}
              onSave={() => openSave(false)}
              onShare={() => saved ? shareDemo() : openSave(true)}
              onExport={exportFile}
              onTheme={toggleTheme}
              onProfile={() => void navigate(settingsHref)}
              onNotifications={() => setNotice('Новых уведомлений в демоверсии нет.')}
            />
          </div>
          {active.hasResult && (
            <>
              <div className={styles.toolbar}>
                <ReportToolbar parametersOpen={parametersOpen} view={view}
                  onToggleParameters={() => setParametersOpen((open) => !open)}
                  onView={setView} onRefresh={() => setNotice('Демоданные актуальны.')} />
              </div>
              <div className={styles.parameters} hidden={!parametersOpen}>
                <ReportParameters department={department} visibleColumns={visibleColumns}
                  onDepartment={setDepartment} onColumns={setVisibleColumns} />
              </div>
            </>
          )}
          <div className={styles.result} id="workspace-report">
            {active.hasResult ? (
              <ReportResult view={view} rows={rows} visibleColumns={visibleColumns}
                onCopySql={() => void copy(reportSql, 'SQL скопирован.')} />
            ) : (
              <p className={styles.emptyResult}>
                {active.messages.length === 0 ? 'Задайте вопрос в чате.' : 'В этом диалоге пока нет отчёта.'}
              </p>
            )}
          </div>
          <div className={styles.chat} ref={chatRegion} hidden={!chatOpen}>
            <ChatPanel key={active.id} title={conversationTitle} white={white}
              hasResult={active.hasResult} messages={active.messages} onClose={closeChat}
              onReset={resetConversation} onSend={sendMessage} />
          </div>
        </main>
        {historyOpen && (
          <ConversationHistory
            conversations={conversations}
            activeId={active.id}
            onClose={() => closeHistory(true)}
            onCreate={() => {
              createConversation();
              closeHistory(false);
              openChat();
            }}
            onSelect={(id) => {
              selectConversation(id);
              closeHistory(false);
              openChat();
            }}
          />
        )}
      </div>
      <dialog ref={saveDialog} className={styles.dialog} aria-labelledby="save-report-title"
        onClose={() => { shareAfterSave.current = false; }}>
        <form onSubmit={(event) => {
          event.preventDefault();
          const value = new FormData(event.currentTarget).get('title');
          if (typeof value !== 'string' || !value.trim()) return;
          const share = shareAfterSave.current;
          setTitle(value.trim());
          setSaved(true);
          saveDialog.current?.close();
          if (share) shareDemo();
          else setNotice('Пример отчёта сохранён в этой вкладке.');
        }}>
          <h2 id="save-report-title">Сохранить отчёт</h2>
          <TextField name="title" label="Название отчёта" key={title} defaultValue={title} required maxLength={120} />
          <div className={styles.dialogActions}>
            <Button variant="secondary" size="compact" onClick={() => saveDialog.current?.close()}>Отмена</Button>
            <Button type="submit" size="compact">Сохранить</Button>
          </div>
        </form>
      </dialog>
      <div className={styles.status} data-visible={Boolean(notice)}>
        <span role="status">{notice}</span>
        {notice && <button type="button" aria-label="Закрыть уведомление" onClick={() => setNotice('')}>×</button>}
      </div>
    </div>
  );
}

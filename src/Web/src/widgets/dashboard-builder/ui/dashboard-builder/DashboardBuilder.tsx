import { type ComponentType, useCallback, useEffect, useRef, useState } from 'react';
import type { DashboardSource } from '@/entities/dashboard';
import grain from '@/shared/styles/page-grain.module.css';
import { Button } from '@/shared/ui/button/Button';
import { maxPrintPages } from '../../lib/print-layout';
import { appendWidget } from '../../model/layout';
import { useDashboard, type BoardRoute } from '../../model/use-dashboard';
import { BoardGrid } from '../board-grid/BoardGrid';
import { BuilderSidebar, type DashboardChatProps } from '../builder-sidebar/BuilderSidebar';
import { DashboardPrint } from '../dashboard-print/DashboardPrint';
import { DashboardRefresh } from '../dashboard-refresh/DashboardRefresh';
import styles from './DashboardBuilder.module.css';

const clock = new Intl.DateTimeFormat('ru-RU', { timeStyle: 'medium' });

function statusText(board: ReturnType<typeof useDashboard>) {
  if (board.editing) return board.dirty ? 'Есть изменения' : 'Редактирование';
  if (board.refreshing) return 'Обновляем данные…';
  if (board.refreshedAt) return `Обновлено в ${clock.format(new Date(board.refreshedAt))}`;
  return board.saved?.canEdit ? 'Сохранён' : 'Только просмотр';
}

export function DashboardBuilder({ Chat, ...route }: BoardRoute & { Chat?: ComponentType<DashboardChatProps> }) {
  const board = useDashboard(route);
  const { busy, editing, notice, setNotice, link, saved, title, widgets } = board;
  const [printing, setPrinting] = useState(false);
  const [hidden, setHidden] = useState(false);
  const [dragging, setDragging] = useState<DashboardSource>();
  const sidebar = editing && !board.unavailable;
  const canRefresh = !editing && saved?.canEdit
    && saved.sources.some(source => source.kind !== 'text' && source.canRefresh !== false);
  const dialog = useRef<HTMLDialogElement>(null);
  const finishPrint = useCallback(() => setPrinting(false), []);

  useEffect(() => {
    if (link) dialog.current?.showModal();
    else dialog.current?.close();
  }, [link]);

  useEffect(() => {
    if (!notice) return;
    const timeout = window.setTimeout(() => setNotice(''), 6500);
    return () => window.clearTimeout(timeout);
  }, [notice, setNotice]);

  async function copy() {
    try {
      await navigator.clipboard.writeText(link);
      board.setLink('');
      setNotice('Ссылка скопирована.');
    } catch {
      dialog.current?.querySelector('input')?.select();
    }
  }

  if (board.loading || board.error) return <main className={styles.state}>
    <p>{board.error || 'Открываем дашборд…'}</p>
    {board.error && <Button onClick={board.back}>К дашбордам</Button>}
  </main>;

  return <main className={`${styles.page} ${grain.grain}`}>
    <header className={styles.top}>
      <button className={styles.back} aria-label="К дашбордам" onClick={board.back} title="К дашбордам">
        <svg width="20" height="20" viewBox="0 0 20 20" fill="none" stroke="currentColor" strokeWidth="1.6" aria-hidden="true">
          <path d="M17 10H3m6-6-6 6 6 6" />
        </svg>
      </button>
      <div className={styles.heading}>
        <small aria-live="polite">
          {editing ? 'Конструктор дашбордов' : 'Дашборд'} · {statusText(board)}
        </small>
        {editing
          ? <input aria-label="Название дашборда" placeholder="Название дашборда" maxLength={120} value={title}
              disabled={busy} onFocus={e => e.currentTarget.select()} onChange={e => board.setTitle(e.target.value)} />
          : <h1 title={title}>{title}</h1>}
      </div>
      <div className={styles.actions}>
        {editing && <>
          {sidebar && <Button size="compact" variant="secondary" onClick={() => setHidden(!hidden)}>
            {hidden ? 'Показать виджеты' : 'Скрыть панель'}
          </Button>}
          <Button size="compact" variant="secondary" onClick={board.undo} title="Отменить действие" aria-label="Отменить действие"
            disabled={!board.canUndo || busy}>↶</Button>
          {saved && <Button size="compact" variant="secondary" disabled={busy} onClick={board.cancel}>Отмена</Button>}
        </>}
        {canRefresh && <DashboardRefresh disabled={busy || printing || Boolean(link)}
          refreshing={board.refreshing} onRefresh={board.refresh} />}
        {!editing && saved?.canShare && <Button variant="secondary" size="compact" disabled={busy}
          onClick={board.openLink}>Поделиться</Button>}
        <Button size="compact" variant="secondary" disabled={!widgets.length || printing || busy}
          title={`До ${maxPrintPages} страниц. Все строки таблицы можно скачать в CSV.`}
          onClick={() => setPrinting(true)}>Экспорт в PDF</Button>
        {editing
          ? <Button size="compact" disabled={busy || !title.trim() || !widgets.length || !board.dirty}
              onClick={board.save}>Сохранить</Button>
          : saved?.canEdit && <Button size="compact" disabled={busy} onClick={board.edit}>Редактировать</Button>}
      </div>
    </header>
    <div className={styles.body} data-library={sidebar && !hidden} inert={(busy && !board.refreshing) || printing}>
      {sidebar && <div className={styles.rail} hidden={hidden}>
        <BuilderSidebar Chat={Chat} conversationId={board.conversationId} library={board.library} widgets={widgets} white={route.white}
          onAdd={source => board.change(appendWidget(widgets, source))} onDrag={setDragging}
          onReload={board.reload} onNotice={setNotice} />
      </div>}
      <BoardGrid widgets={widgets} sources={board.sources} dragging={dragging}
        editing={editing} onChange={board.change} />
    </div>
    {notice && <div className={styles.toast} role="status">{notice}
      <button aria-label="Закрыть уведомление" onClick={() => setNotice('')}>×</button></div>}
    <dialog className={styles.dialog} ref={dialog} onClose={() => board.setLink('')} aria-label="Поделиться дашбордом">
      <h2>Ссылка на дашборд</h2>
      <p>Получатели с подходящими правами увидят сохранённые виджеты. История чата останется у вас.</p>
      <input readOnly value={link} aria-label="Ссылка на дашборд" onFocus={e => e.currentTarget.select()} />
      <div className={styles.actions}>
        <Button variant="secondary" size="compact" onClick={board.revoke} disabled={busy}>Отозвать ссылку</Button>
        <Button variant="secondary" size="compact" onClick={() => board.setLink('')}>Закрыть</Button>
        <Button size="compact" onClick={copy}>Скопировать</Button>
      </div>
    </dialog>
    {printing && <DashboardPrint title={title} widgets={widgets} sources={board.sources} onDone={finishPrint} />}
  </main>;
}

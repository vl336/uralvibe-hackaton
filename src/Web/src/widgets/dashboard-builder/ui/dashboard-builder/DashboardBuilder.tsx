import { useCallback, useEffect, useRef, useState } from 'react';
import type { DashboardSource, DashboardSummary } from '@/entities/dashboard';
import { ActionMenu } from '@/shared/ui/action-menu/ActionMenu';
import { Select } from '@/shared/ui/select/Select';
import { Button } from '@/shared/ui/button/Button';
import { maxPrintPages } from '../../lib/print-layout';
import { appendWidget } from '../../model/layout';
import { useDashboard, type BoardOptions } from '../../model/use-dashboard';
import { BoardGrid } from '../board-grid/BoardGrid';
import { SourceLibrary } from '../source-library/SourceLibrary';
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

type Props = BoardOptions & {
  active: boolean;
  resultId?: string;
  boards: DashboardSummary[];
  onSelect: (id: string) => void;
  onDirtyChange: (dirty: boolean) => void;
  onRetry: () => void;
};

export function DashboardBuilder(props: Props) {
  const { boards, onSelect, onDirtyChange, resultId } = props;
  const board = useDashboard(props);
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
    onDirtyChange(board.dirty);
    return () => onDirtyChange(false);
  }, [board.dirty, onDirtyChange]);

  const previous = useRef(resultId);
  const { reload, loading } = board;
  useEffect(() => {
    if (!editing) {
      previous.current = resultId;
      return;
    }
    if (!props.active || loading || resultId === previous.current) return;
    const controller = new AbortController();
    void reload(controller.signal).then(() => {
      if (!controller.signal.aborted) previous.current = resultId;
    }).catch(() => {
      if (!controller.signal.aborted) setNotice('Не удалось загрузить новые виджеты диалога.');
    });
    return () => controller.abort();
  }, [props.active, resultId, editing, loading, reload, setNotice]);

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

  if (board.loading || board.error) return <section className={styles.state}>
    <p>{board.error || 'Открываем дашборд…'}</p>
    {board.error && <Button onClick={props.onRetry}>Повторить</Button>}
  </section>;

  return <section className={styles.page}>
    <header className={styles.top}>
      {!editing && boards.length > 1
        ? <Select label={`Дашборды диалога · ${statusText(board)}`} aria-label="Дашборд диалога"
            className={styles.switcher} value={props.id} disabled={busy}
            onChange={event => onSelect(event.target.value)}>
            {boards.map(item => <option key={item.id} value={item.id}>{item.title}</option>)}
          </Select>
        : <div className={styles.heading}>
            <small aria-live="polite">
              {editing ? 'Конструктор дашбордов' : 'Дашборд'} · {statusText(board)}
            </small>
            {editing
              ? <input aria-label="Название дашборда" placeholder="Название дашборда" maxLength={120} value={title}
                  disabled={busy} onFocus={e => e.currentTarget.select()} onChange={e => board.setTitle(e.target.value)} />
              : <h2 title={title}>{title}</h2>}
          </div>}
      <div className={styles.actions}>
        {props.conversationId && !editing && <Button size="compact" variant="secondary" disabled={busy}
          onClick={() => onSelect('new')}>+ Создать дашборд</Button>}
        {editing && <>
          {sidebar && <Button size="compact" variant="secondary" onClick={() => setHidden(!hidden)}>
            {hidden ? 'Показать виджеты' : 'Скрыть панель'}
          </Button>}
          <Button size="compact" variant="secondary" onClick={board.undo} title="Отменить действие" aria-label="Отменить действие"
            disabled={!board.canUndo || busy}>↶</Button>
          {saved && <Button size="compact" variant="secondary" disabled={busy} onClick={board.cancel}>Отмена</Button>}
          {!saved && boards.length > 0 && <Button size="compact" variant="secondary"
            disabled={busy} onClick={() => onSelect(boards[0].id)}>Отмена</Button>}
        </>}
        {canRefresh && <DashboardRefresh disabled={busy || printing || Boolean(link) || !props.active}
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
        {!editing && saved?.canEdit && props.conversationId && <ActionMenu compact align="end" label="Действия дашборда"
          items={[{ id: 'delete', label: 'Удалить дашборд', disabled: busy, onSelect: board.remove }]} />}
      </div>
    </header>
    <div className={styles.body} data-library={sidebar && !hidden} inert={(busy && !board.refreshing) || printing}>
      {sidebar && <aside className={styles.rail} hidden={hidden} aria-label="Виджеты диалога">
        <h3>Виджеты диалога <span>{board.library.length}</span></h3>
        <SourceLibrary library={board.library} widgets={widgets}
          onAdd={source => board.change(appendWidget(widgets, source))} onDrag={setDragging} />
      </aside>}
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
  </section>;
}

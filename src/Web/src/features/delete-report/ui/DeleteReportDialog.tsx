import { useEffect, useRef, useState } from 'react';
import { deleteReport } from '@/entities/report';
import { ApiError } from '@/shared/api';
import { Button } from '@/shared/ui/button/Button';
import styles from './DeleteReportDialog.module.css';

type Props = {
  report: { id: string; title: string };
  getAccessToken: () => Promise<string | null>;
  onClose: () => void;
  onDeleted: () => void;
};

export function DeleteReportDialog({ report, getAccessToken, onClose, onDeleted }: Props) {
  const dialog = useRef<HTMLDialogElement>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  useEffect(() => { dialog.current?.showModal(); }, []);

  async function confirm() {
    setBusy(true);
    setError('');
    try {
      const token = await getAccessToken();
      if (!token) {
        setError('Сессия истекла. Выполните вход повторно.');
        return;
      }
      await deleteReport(report.id, token);
      if (dialog.current?.open) onDeleted();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Не удалось удалить отчёт.');
    } finally {
      setBusy(false);
    }
  }

  return (
    <dialog ref={dialog} className={styles.dialog} aria-labelledby="delete-title" onClose={onClose}
      onCancel={(event) => { if (busy) event.preventDefault(); }}>
      <h2 id="delete-title">Удалить отчёт «{report.title}»?</h2>
      <p>Все сохранённые версии отчёта будут удалены. Ссылки на него перестанут работать. Диалог сохранится.</p>
      {error && <p role="alert">{error}</p>}
      <div className={styles.dialogActions}>
        <Button size="compact" variant="secondary" disabled={busy} onClick={onClose}>Отмена</Button>
        <Button size="compact" disabled={busy} onClick={() => void confirm()}>{busy ? 'Удаление…' : 'Удалить'}</Button>
      </div>
    </dialog>
  );
}

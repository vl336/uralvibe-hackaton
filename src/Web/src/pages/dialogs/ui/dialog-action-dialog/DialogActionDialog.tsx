import { useEffect, useId, useRef, useState, type FormEvent } from 'react';
import { ApiError } from '@/shared/api';
import { Button } from '@/shared/ui/button/Button';
import { TextField } from '@/shared/ui/text-field/TextField';
import type { DialogChange } from '../../model/use-dialogs';
import styles from './DialogActionDialog.module.css';

const maxTitleLength = 120;

type Props = {
  kind: DialogChange['kind'];
  title: string;
  onConfirm: (change: DialogChange) => Promise<void>;
  onClose: () => void;
};

export function DialogActionDialog({ kind, title, onConfirm, onClose }: Props) {
  const dialog = useRef<HTMLDialogElement>(null);
  const headingId = useId();
  const descriptionId = useId();
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const rename = kind === 'rename';
  const actions = {
    rename: ['Переименовать чат', '', 'Сохранить'],
    delete: ['Удалить чат?', 'Чат исчезнет из истории. Сохранённые отчёты останутся доступны.', 'Удалить'],
    archive: ['Отправить чат в архив?', 'Чат можно будет восстановить из вкладки «Архив».', 'В архив'],
    restore: ['Восстановить чат?', 'Чат вернётся в список активных диалогов.', 'Восстановить'],
  };
  const [heading, description, submitLabel] = actions[kind];

  useEffect(() => {
    if (dialog.current && !dialog.current.open) dialog.current.showModal();
  }, []);

  function close() {
    dialog.current?.close();
    onClose();
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy) return;

    const newTitle = String(new FormData(event.currentTarget).get('title') ?? '').trim();
    if (rename && !newTitle) {
      setError('Введите название чата.');
      return;
    }

    setError('');
    setBusy(true);
    try {
      await onConfirm(rename ? { kind: 'rename', title: newTitle } : { kind });
      close();
    } catch (error) {
      setError(error instanceof ApiError
        ? error.message
        : rename ? 'Не удалось переименовать чат.' : 'Не удалось изменить чат.');
      setBusy(false);
    }
  }

  return (
    <dialog
      ref={dialog}
      className={styles.dialog}
      aria-labelledby={headingId}
      aria-describedby={rename ? undefined : descriptionId}
      onCancel={(event) => {
        event.preventDefault();
        if (!busy) close();
      }}
    >
      <form className={styles.form} onSubmit={(event) => void submit(event)}>
        <h2 id={headingId}>{heading}</h2>
        {rename ? (
          <TextField
            name="title"
            label="Название чата"
            defaultValue={title.slice(0, maxTitleLength)}
            maxLength={maxTitleLength}
            required
            disabled={busy}
            error={error}
          />
        ) : (
          <>
            <p id={descriptionId}>{description}</p>
            {error && <p role="alert">{error}</p>}
          </>
        )}
        <div className={styles.actions}>
          <Button size="compact" variant="secondary" disabled={busy} onClick={close}>
            Отмена
          </Button>
          <Button type="submit" size="compact" disabled={busy}>
            {submitLabel}
          </Button>
        </div>
      </form>
    </dialog>
  );
}

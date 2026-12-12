import { useState, type FormEvent } from 'react';
import { ApiError } from '@/shared/api';
import { Button } from '@/shared/ui/button/Button';
import { TextField } from '@/shared/ui/text-field/TextField';
import paper from '../../assets/profile-paper.png';
import { ProfileCard } from '../profile-card/ProfileCard';
import styles from './ProfileDetails.module.css';

type Props = {
  name: string;
  email: string;
  role: string;
  initials: string;
  onChangeName: (name: string) => Promise<void>;
};

export function ProfileDetails({ name, email, role, initials, onChangeName }: Props) {
  const [draft, setDraft] = useState<string | null>(null);
  const [pending, setPending] = useState(false);
  const [error, setError] = useState('');
  const [saved, setSaved] = useState(false);

  async function saveName(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (pending || draft === null) return;
    const nextName = draft.trim();
    if (!nextName) {
      setError('Укажите имя.');
      return;
    }
    if (nextName === name) {
      setDraft(null);
      return;
    }

    setPending(true);
    setError('');
    try {
      await onChangeName(nextName);
      setDraft(null);
      setSaved(true);
    } catch (failure) {
      const fieldError = failure instanceof ApiError ? failure.errors?.name?.[0] : undefined;
      setError(fieldError ?? 'Не удалось сохранить имя. Попробуйте ещё раз.');
    } finally {
      setPending(false);
    }
  }

  return (
    <ProfileCard title="Профиль" paper={paper} className={styles.details}>
      <div className={styles.identity}>
        <span className={styles.avatar} aria-hidden="true">{initials}</span>
        <div className={styles.person}>
          <p>{name}</p>
          <p>{role}</p>
        </div>
        {draft === null && (
          <Button size="compact" variant="secondary" onClick={() => {
            setDraft(name);
            setError('');
            setSaved(false);
          }}>Изменить имя</Button>
        )}
      </div>
      {draft !== null && (
        <form className={styles.form} onSubmit={(event) => void saveName(event)}>
          <TextField autoFocus autoComplete="name" compact label="Имя" maxLength={160} value={draft}
            disabled={pending} error={error || undefined} onChange={(event) => setDraft(event.target.value)} />
          <div className={styles.actions}>
            <Button type="submit" size="compact" disabled={pending}>{pending ? 'Сохранение…' : 'Сохранить'}</Button>
            <Button size="compact" variant="secondary" disabled={pending} onClick={() => setDraft(null)}>Отмена</Button>
          </div>
        </form>
      )}
      <dl className={styles.fields}>
        <div><dt>Электронная почта</dt><dd>{email}</dd></div>
      </dl>
      {saved && <p className={styles.caption} role="status">Имя сохранено.</p>}
    </ProfileCard>
  );
}

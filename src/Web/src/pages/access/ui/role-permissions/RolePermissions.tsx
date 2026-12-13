import { useState, type FormEvent } from 'react';
import { getUserRoleLabel } from '@/entities/user';
import type { AccessRole } from '@/features/access-admin';
import { Button } from '@/shared/ui/button/Button';
import styles from './RolePermissions.module.css';

const labels = new Map([
  ['analytics.execute', 'Запуск аналитики'],
  ['reports.share', 'Предоставление доступа к отчётам'],
]);

type Props = {
  role: AccessRole;
  available: string[];
  onSave: (role: AccessRole, permissions: string[]) => Promise<void>;
};

export function RolePermissions({ role, available, onSave }: Props) {
  const [draft, setDraft] = useState<string[] | null>(null);
  const [saving, setSaving] = useState(false);
  const [status, setStatus] = useState('');
  const [error, setError] = useState('');
  const permissions = draft ?? role.permissions;
  const dirty = permissions.length !== role.permissions.length
    || permissions.some(permission => !role.permissions.includes(permission));

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!dirty || saving) return;
    setSaving(true);
    setError('');
    setStatus('');
    try {
      await onSave(role, permissions);
      setDraft(null);
      setStatus('Разрешения сохранены.');
    } catch (error) {
      setError(error instanceof Error ? error.message : 'Не удалось сохранить разрешения.');
    } finally {
      setSaving(false);
    }
  }

  return (
    <form className={styles.form} onSubmit={(event) => void submit(event)}>
      <fieldset disabled={saving}>
        <legend>Разрешения роли «{getUserRoleLabel(role.code, role.name)}»</legend>
        {available.filter((permission) => role.code === 'ADMIN'
          ? permission === 'analytics.execute'
          : permission !== 'access.roles.manage').map((permission) => (
          <label key={permission}>
            <input type="checkbox" checked={permissions.includes(permission)} onChange={(event) => {
              setDraft(event.currentTarget.checked
                ? [...permissions, permission]
                : permissions.filter((item) => item !== permission));
              setStatus('');
              setError('');
            }} />
            {labels.get(permission) ?? permission}
          </label>
        ))}
        <Button type="submit" variant="secondary" size="compact" disabled={!dirty}>Сохранить разрешения</Button>
      </fieldset>
      {status && <p role="status">{status}</p>}
      {error && <p role="alert">{error}</p>}
    </form>
  );
}

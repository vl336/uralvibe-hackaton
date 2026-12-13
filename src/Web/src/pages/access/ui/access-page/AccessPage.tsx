import { useState } from 'react';
import { useSearchParams } from 'react-router';
import { getUserRoleLabel } from '@/entities/user';
import type { AccessAssignment } from '@/features/access-admin';
import { useAuth } from '@/features/auth';
import { Button } from '@/shared/ui/button/Button';
import { AppSectionLayout } from '@/widgets/app-section-layout';
import rolesPaper from '../../assets/roles-paper.png';
import { useAdminAccess } from '../../model/use-admin-access';
import { AccessEditor } from '../access-editor/AccessEditor';
import { AccessSection } from '../access-section/AccessSection';
import { AccessUsers } from '../access-users/AccessUsers';
import { RolePermissions } from '../role-permissions/RolePermissions';
import styles from './AccessPage.module.css';

const roleDescriptions = new Map([
  ['HR', 'Аналитика по всей компании или по назначенным подразделениям. Зарплатные показатели закрыты.'],
  ['MANAGER', 'Аналитика по назначенным подразделениям. Можно включить дочерние подразделения.'],
  ['ADMIN', 'Управление ролями и назначениями. Аналитика по всей компании при наличии разрешения.'],
  ['MEMBER', 'Доступ к личному кабинету.'],
]);

export function AccessPage() {
  const [params] = useSearchParams();
  const { user } = useAuth();
  const { data, error, retry, save, savePermissions } = useAdminAccess();
  const [selectedId, setSelectedId] = useState('');
  const [saving, setSaving] = useState(false);
  const white = params.get('theme') === 'white';
  const selected = data?.users.find(({ id }) => id === selectedId) ?? data?.users[0];

  if (!user) return null;

  async function saveSelected(assignment: AccessAssignment) {
    if (!selected || saving) return;
    setSaving(true);
    try {
      await save(selected.id, assignment);
      if (selected.id === user?.id && assignment.roleCode !== user.role) {
        window.location.replace(white ? '/settings?theme=white' : '/settings');
      }
    } finally {
      setSaving(false);
    }
  }

  return (
    <AppSectionLayout section="access" breadcrumb="Роли и доступы" white={white} role={getUserRoleLabel(user.role)}>
      <header className={styles.title}>
        <h1>Роли и доступы</h1>
        <p>Управляйте тем, какие кадровые данные агент может читать от имени пользователя.</p>
      </header>
      {error ? (
        <div className={styles.status} role="alert">
          <span>{error}</span>
          <Button variant="secondary" onClick={retry}>Повторить</Button>
        </div>
      ) : data ? (
        <div className={styles.layout}>
          <div className={styles.directory}>
            <AccessUsers users={data.users} roles={data.roles} organizations={data.organizations} disabled={saving}
              selectedId={selected?.id} onSelect={setSelectedId} />
            <AccessSection paper={rolesPaper}>
              <h2>Права по ролям</h2>
              <dl className={styles.roles}>
                {data.roles.map(({ code, name }) => (
                  <div key={code}><dt>{getUserRoleLabel(code, name)}</dt><dd>{roleDescriptions.get(code)}</dd></div>
                ))}
              </dl>
              {data.roles.filter(({ code }) => code !== 'MEMBER').map((role) => (
                <RolePermissions key={role.code} role={role} available={data.availablePermissions} onSave={savePermissions} />
              ))}
            </AccessSection>
          </div>
          {selected && <AccessEditor key={selected.id} user={selected} roles={data.roles} organizations={data.organizations} saving={saving} onSave={saveSelected} />}
        </div>
      ) : <p className={styles.status} role="status">Загружаем пользователей и роли…</p>}
    </AppSectionLayout>
  );
}

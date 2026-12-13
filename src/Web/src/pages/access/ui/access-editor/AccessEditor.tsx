import { useState, type FormEvent } from 'react';
import { getUserInitials, getUserRoleLabel } from '@/entities/user';
import type { AccessAssignment, AccessRole, AdminUser, Organization } from '@/features/access-admin';
import { Button } from '@/shared/ui/button/Button';
import { Select } from '@/shared/ui/select/Select';
import { TextField } from '@/shared/ui/text-field/TextField';
import editorPaper from '../../assets/editor-paper.png';
import { AccessSection } from '../access-section/AccessSection';
import styles from './AccessEditor.module.css';

type Props = {
  user: AdminUser;
  organizations: Organization[];
  roles: AccessRole[];
  saving: boolean;
  onSave: (assignment: AccessAssignment) => Promise<void>;
};

function readScope(user: AdminUser) {
  return user.organizationScopes.map(({ organizationUnitId, includeChildren }) => ({
    id: String(organizationUnitId),
    includeChildren,
  }));
}

export function AccessEditor({ user, organizations, roles, saving, onSave }: Props) {
  const [filter, setFilter] = useState('');
  const [scopeRows, setScopeRows] = useState(() => readScope(user));
  const [roleCode, setRoleCode] = useState(user.roleCode);
  const [allOrganizations, setAllOrganizations] = useState(user.allOrganizations || (
    user.roleCode === 'HR' && user.organizationScopes.length === 0
  ));
  const [error, setError] = useState('');
  const [saved, setSaved] = useState(false);
  const scopedRole = roleCode === 'HR' || roleCode === 'MANAGER';
  const fullScope = roleCode === 'HR' && allOrganizations;

  function edit(update: () => void) {
    update();
    setError('');
    setSaved(false);
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (saving) return;
    const scopes = scopedRole && !fullScope ? scopeRows.map(({ id, includeChildren }) => ({
      organizationUnitId: Number(id), includeChildren,
    })) : [];
    if (scopedRole && !fullScope && (
      (roleCode === 'HR' && scopes.length === 0)
      || scopes.some(({ organizationUnitId }) => !organizations.some(unit => unit.id === organizationUnitId))
      || new Set(scopes.map(({ organizationUnitId }) => organizationUnitId)).size !== scopes.length
    )) {
      setError('Выберите действующие подразделения без повторов.');
      return;
    }

    setError('');
    setSaved(false);
    try {
      await onSave({ roleCode, allOrganizations: roleCode === 'ADMIN' || fullScope, organizationScopes: scopes });
      setSaved(true);
    } catch (error) {
      setError(error instanceof Error ? error.message : 'Не удалось сохранить доступ.');
    }
  }

  function reset() {
    edit(() => {
      setRoleCode(user.roleCode);
      setScopeRows(readScope(user));
      setAllOrganizations(user.allOrganizations || (user.roleCode === 'HR' && user.organizationScopes.length === 0));
    });
  }

  return (
    <AccessSection paper={editorPaper}>
      <form className={styles.form} onSubmit={(event) => void submit(event)} aria-busy={saving}>
        <div>
          <h2>Назначение доступа</h2>
          <p>Измените роль и область видимости данных.</p>
        </div>
        <div className={styles.person}>
          <span aria-hidden="true">{getUserInitials(user.name)}</span>
          <div>{user.name}<small>{user.email}</small></div>
        </div>
        <Select label="Роль" value={roleCode} disabled={saving} onChange={(event) => {
          const nextRole = event.currentTarget.value;
          edit(() => {
            setRoleCode(nextRole);
            if (nextRole === 'HR' && scopeRows.length === 0) setAllOrganizations(true);
          });
        }}>
          {roles.map(({ code, name }) => <option key={code} value={code}>{getUserRoleLabel(code, name)}</option>)}
        </Select>
        {roleCode === 'ADMIN' && <p>Область аналитики администратора охватывает всю компанию.</p>}
        {scopedRole && (
          <fieldset className={styles.scope} disabled={saving}>
            <legend>Подразделения</legend>
            {roleCode === 'HR' && (
              <label><input type="checkbox" checked={fullScope}
                onChange={(event) => edit(() => setAllOrganizations(event.currentTarget.checked))} /> Все подразделения</label>
            )}
            {!fullScope && (
              <>
                {scopeRows.length > 0 && <TextField compact type="search" label="Поиск подразделений"
                  value={filter} onChange={event => setFilter(event.currentTarget.value)} />}
                {roleCode === 'MANAGER' && !scopeRows.length && <p>Без подразделений аналитика будет недоступна.</p>}
                {scopeRows.map((row, index) => (
                  <div className={styles.scopeRow} key={index}>
                    <Select required label={`Подразделение ${index + 1}`} value={row.id}
                      onChange={(event) => {
                        const id = event.currentTarget.value;
                        edit(() => setScopeRows(scopeRows.map((item, position) => position === index ? { ...item, id } : item)));
                      }}>
                      <option value="">Выберите подразделение</option>
                      {row.id && !organizations.some(unit => String(unit.id) === row.id) && (
                        <option disabled value={row.id}>Недействующее подразделение №{row.id}</option>
                      )}
                      {organizations.filter(unit => String(unit.id) === row.id
                        || unit.path.toLowerCase().includes(filter.trim().toLowerCase())).map(unit => (
                        <option value={unit.id} key={unit.id}>{unit.path}</option>
                      ))}
                    </Select>
                    <label className={styles.children}><input type="checkbox" checked={row.includeChildren}
                      onChange={(event) => {
                        const includeChildren = event.currentTarget.checked;
                        edit(() => setScopeRows(scopeRows.map((item, position) =>
                          position === index ? { ...item, includeChildren } : item)));
                      }} /> Включить дочерние</label>
                    <Button size="compact" variant="secondary" aria-label={`Удалить подразделение ${index + 1}`}
                      onClick={() => edit(() => setScopeRows(scopeRows.filter((_, position) => position !== index)))}>×</Button>
                  </div>
                ))}
                <Button size="compact" variant="secondary"
                  onClick={() => edit(() => setScopeRows([...scopeRows, { id: '', includeChildren: true }]))}>
                  Добавить подразделение
                </Button>
              </>
            )}
          </fieldset>
        )}
        {error && <p role="alert">{error}</p>}
        {saved && <p role="status">Доступ сохранён.</p>}
        <div className={styles.actions}>
          <Button size="medium" variant="secondary" disabled={saving} onClick={reset}>Отмена</Button>
          <Button size="medium" type="submit" disabled={saving}>{saving ? 'Сохранение…' : 'Сохранить доступ'}</Button>
        </div>
      </form>
    </AccessSection>
  );
}

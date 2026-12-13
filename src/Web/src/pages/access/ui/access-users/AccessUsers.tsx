import { useState } from 'react';
import { getUserInitials, getUserRoleLabel } from '@/entities/user';
import type { AccessRole, AdminUser, Organization } from '@/features/access-admin';
import { Select } from '@/shared/ui/select/Select';
import { TextField } from '@/shared/ui/text-field/TextField';
import usersPaper from '../../assets/users-paper.png';
import { AccessSection } from '../access-section/AccessSection';
import styles from './AccessUsers.module.css';

type Props = {
  users: AdminUser[];
  organizations: Organization[];
  roles: AccessRole[];
  selectedId: string | undefined;
  disabled: boolean;
  onSelect: (id: string) => void;
};

function scopeLabel(user: AdminUser, names: Map<number, string>) {
  if (user.roleCode === 'ADMIN' || user.allOrganizations || (user.roleCode === 'HR' && user.organizationScopes.length === 0)) {
    return 'Все подразделения';
  }
  return user.organizationScopes.map(({ organizationUnitId }) => names.get(organizationUnitId) ?? `Недействующее подразделение №${organizationUnitId}`).join(', ') || 'Нет доступа';
}

export function AccessUsers({ users, organizations, roles, selectedId, disabled, onSelect }: Props) {
  const [search, setSearch] = useState('');
  const [roleFilter, setRoleFilter] = useState('');
  const names = new Map(organizations.map(unit => [unit.id, unit.name]));
  const roleNames = new Map(roles.map(({ code, name }) => [code, getUserRoleLabel(code, name)]));
  const query = search.trim().toLocaleLowerCase('ru');
  const visibleUsers = users.filter(({ name, email, roleCode }) =>
    (!roleFilter || roleFilter === roleCode)
    && (name.toLocaleLowerCase('ru').includes(query) || email.toLowerCase().includes(query)));

  return (
    <AccessSection paper={usersPaper}>
      <header className={styles.header}>
        <h2>Пользователи</h2>
        <span>Найдено: {visibleUsers.length}</span>
      </header>
      <div className={styles.filters}>
        <TextField compact type="search" label="Поиск" placeholder="Поиск по имени или почте"
          value={search} onChange={(event) => setSearch(event.currentTarget.value)} />
        <Select label="Фильтр по роли" value={roleFilter} onChange={(event) => setRoleFilter(event.currentTarget.value)}>
          <option value="">Все роли</option>
          {roles.map(({ code, name }) => <option key={code} value={code}>{getUserRoleLabel(code, name)}</option>)}
        </Select>
      </div>
      {visibleUsers.length > 0 ? (
        <table className={styles.table}>
          <thead><tr><th>Пользователь</th><th>Роль</th><th>Подразделения</th></tr></thead>
          <tbody>
            {visibleUsers.map((user) => (
              <tr key={user.id} onClick={() => !disabled && onSelect(user.id)} data-selected={user.id === selectedId || undefined}>
                <td>
                  <button type="button" className={styles.user} aria-pressed={user.id === selectedId}
                    disabled={disabled}>
                    <span className={styles.avatar} aria-hidden="true">{getUserInitials(user.name)}</span>
                    <span>{user.name}<small>{user.email}</small></span>
                  </button>
                </td>
                <td>{roleNames.get(user.roleCode) ?? getUserRoleLabel(user.roleCode)}</td>
                <td>{scopeLabel(user, names)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      ) : <p className={styles.empty}>Пользователи не найдены.</p>}
    </AccessSection>
  );
}

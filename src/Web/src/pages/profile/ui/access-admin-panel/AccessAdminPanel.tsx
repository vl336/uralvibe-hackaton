import { useCallback, useEffect, useState } from 'react';
import { formatUserRole, type OrganizationScope } from '@/entities/user';
import {
  getAccessRoles,
  getAdminUsers,
  replaceRolePermissions,
  replaceUserRole,
  type AccessRole,
  type AdminUser,
} from '@/features/access-admin';
import { useAuth } from '@/features/auth';
import { ApiError } from '@/shared/api';
import { Button } from '@/shared/ui/button/Button';
import paper from '../../assets/access-paper.png';
import { ProfileCard } from '../profile-card/ProfileCard';
import styles from './AccessAdminPanel.module.css';

type UserDraft = {
  roleCode: string;
  allOrganizations: boolean;
  scopesInput: string;
  includeChildren: boolean;
};

const permissionLabels: Record<string, string> = {
  'access.roles.manage': 'Управление ролями',
  'analytics.execute': 'Выполнение аналитики',
  'reports.share': 'Публикация отчётов',
};

function formatScopesInput(scopes: OrganizationScope[]): string {
  return scopes.map((scope) => scope.organizationUnitId).join(', ');
}

function parseScopesInput(input: string, includeChildren: boolean): OrganizationScope[] {
  const tokens = input
    .split(/[\s,;]+/)
    .map((part) => part.trim())
    .filter(Boolean);
  const ids = Array.from(new Set(tokens.map((token) => Number(token))));
  if (ids.some((id) => !Number.isInteger(id) || id <= 0 || id > 2_147_483_647)) {
    throw new Error('Укажите положительные числовые ID подразделений через запятую.');
  }
  return ids.map((organizationUnitId) => ({ organizationUnitId, includeChildren }));
}

function toUserDraft(user: AdminUser): UserDraft {
  return {
    roleCode: user.roleCode,
    allOrganizations: user.allOrganizations,
    scopesInput: formatScopesInput(user.organizationScopes),
    includeChildren: user.organizationScopes[0]?.includeChildren ?? true,
  };
}

export function AccessAdminPanel({ onNotice }: { onNotice: (message: string) => void }) {
  const { getAccessToken } = useAuth();
  const [users, setUsers] = useState<AdminUser[]>([]);
  const [roles, setRoles] = useState<AccessRole[]>([]);
  const [availablePermissions, setAvailablePermissions] = useState<string[]>([]);
  const [userDrafts, setUserDrafts] = useState<Record<string, UserDraft>>({});
  const [roleDrafts, setRoleDrafts] = useState<Record<string, string[]>>({});
  const [loading, setLoading] = useState(true);
  const [savingId, setSavingId] = useState<string | null>(null);
  const [error, setError] = useState('');

  const loadData = useCallback(async (signal?: AbortSignal) => {
    setLoading(true);
    setError('');
    try {
      const token = await getAccessToken();
      if (!token) return;
      const [loadedUsers, loadedRoles] = await Promise.all([
        getAdminUsers(token, signal),
        getAccessRoles(token, signal),
      ]);
      setUsers(loadedUsers);
      setRoles(loadedRoles.roles);
      setAvailablePermissions(loadedRoles.availablePermissions);
      setUserDrafts(Object.fromEntries(loadedUsers.map((item) => [item.id, toUserDraft(item)])));
      setRoleDrafts(Object.fromEntries(loadedRoles.roles.map((item) => [item.code, item.permissions])));
    } catch (err) {
      if (err instanceof DOMException && err.name === 'AbortError') return;
      setError(err instanceof ApiError ? err.message : 'Не удалось загрузить пользователей и роли.');
    } finally {
      setLoading(false);
    }
  }, [getAccessToken]);

  useEffect(() => {
    const controller = new AbortController();
    void loadData(controller.signal);
    return () => controller.abort();
  }, [loadData]);

  async function saveUser(user: AdminUser) {
    const draft = userDrafts[user.id];
    if (!draft) return;

    setSavingId(user.id);
    setError('');
    try {
      const isHr = draft.roleCode === 'HR';
      const isManager = draft.roleCode === 'MANAGER';
      const allOrganizations = isHr ? draft.allOrganizations : false;
      const organizationScopes = (isManager || (isHr && !allOrganizations))
        ? parseScopesInput(draft.scopesInput, draft.includeChildren)
        : [];

      if ((isManager || (isHr && !allOrganizations)) && organizationScopes.length === 0) {
        setError('Для выбранной роли укажите хотя бы один ID подразделения.');
        return;
      }

      const token = await getAccessToken();
      if (!token) return;
      await replaceUserRole(token, user.id, {
        roleCode: draft.roleCode,
        allOrganizations,
        organizationScopes,
      });
      onNotice(`Роль пользователя ${user.name} обновлена.`);
      await loadData();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Не удалось сохранить роль пользователя.');
    } finally {
      setSavingId(null);
    }
  }

  async function saveRole(role: AccessRole) {
    const permissions = roleDrafts[role.code] ?? [];
    setSavingId(role.code);
    setError('');
    try {
      const token = await getAccessToken();
      if (!token) return;
      await replaceRolePermissions(token, role.code, {
        permissions,
        dataGrants: role.dataGrants,
      });
      onNotice(`Разрешения роли ${role.name} обновлены.`);
      await loadData();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Не удалось сохранить разрешения роли.');
    } finally {
      setSavingId(null);
    }
  }

  function updateUserDraft(userId: string, patch: Partial<UserDraft>) {
    setUserDrafts((current) => {
      const prev = current[userId];
      if (!prev) return current;
      return { ...current, [userId]: { ...prev, ...patch } };
    });
  }

  function toggleRolePermission(roleCode: string, permission: string) {
    setRoleDrafts((current) => {
      const existing = current[roleCode] ?? [];
      const next = existing.includes(permission)
        ? existing.filter((item) => item !== permission)
        : [...existing, permission];
      return { ...current, [roleCode]: next };
    });
  }

  return (
    <ProfileCard title="Администрирование ролей и доступа" paper={paper} className={styles.panel}>
      <p className={styles.caption}>Назначение ролей пользователям, областей подразделений и разрешений.</p>
      {error && <p className={styles.error} role="alert">{error}</p>}
      {loading ? (
        <p className={styles.caption}>Загрузка пользователей и ролей...</p>
      ) : (
        <div className={styles.sections}>
          <section className={styles.section}>
            <h3 className={styles.heading}>Пользователи</h3>
            <ul className={styles.list}>
              {users.map((item) => {
                const draft = userDrafts[item.id] ?? toUserDraft(item);
                const needsScopes = draft.roleCode === 'MANAGER' || (draft.roleCode === 'HR' && !draft.allOrganizations);
                return (
                  <li key={item.id} className={styles.row}>
                    <div className={styles.meta}>
                      <span className={styles.name}>{item.name}</span>
                      <span className={styles.caption}>{item.email}</span>
                    </div>
                    <div className={styles.controls}>
                      <select
                        className={styles.select}
                        aria-label={`Роль для ${item.name}`}
                        value={draft.roleCode}
                        onChange={(event) => updateUserDraft(item.id, { roleCode: event.target.value })}
                      >
                        {roles.map((role) => (
                          <option key={role.code} value={role.code}>
                            {formatUserRole(role.code)} ({role.code})
                          </option>
                        ))}
                      </select>
                      {draft.roleCode === 'HR' && (
                        <label className={styles.checkbox}>
                          <input
                            type="checkbox"
                            checked={draft.allOrganizations}
                            onChange={(event) => updateUserDraft(item.id, { allOrganizations: event.target.checked })}
                          />
                          <span>Вся компания</span>
                        </label>
                      )}
                      {needsScopes && (
                        <>
                          <input
                            type="text"
                            className={styles.input}
                            placeholder="ID подразделений, напр. 101, 104"
                            aria-label={`Подразделения для ${item.name}`}
                            value={draft.scopesInput}
                            onChange={(event) => updateUserDraft(item.id, { scopesInput: event.target.value })}
                          />
                          <label className={styles.checkbox}>
                            <input
                              type="checkbox"
                              checked={draft.includeChildren}
                              onChange={(event) => updateUserDraft(item.id, { includeChildren: event.target.checked })}
                            />
                            <span>С дочерними</span>
                          </label>
                        </>
                      )}
                      <Button
                        size="compact"
                        variant="secondary"
                        disabled={savingId === item.id}
                        onClick={() => void saveUser(item)}
                      >
                        {savingId === item.id ? 'Сохранение...' : 'Сохранить'}
                      </Button>
                    </div>
                  </li>
                );
              })}
            </ul>
          </section>

          <section className={styles.section}>
            <h3 className={styles.heading}>Разрешения ролей</h3>
            <ul className={styles.list}>
              {roles.map((role) => {
                const locked = role.code === 'ADMIN' || role.code === 'MEMBER';
                const currentPermissions = roleDrafts[role.code] ?? role.permissions;
                return (
                  <li key={role.code} className={styles.row}>
                    <div className={styles.meta}>
                      <span className={styles.name}>{role.name} ({role.code})</span>
                      <span className={styles.caption}>
                        {role.dataGrants.length > 0
                          ? `Ограничено источников: ${role.dataGrants.length}`
                          : 'Все источники без ограничений по таблицам'}
                      </span>
                    </div>
                    <div className={styles.controls}>
                      {availablePermissions
                        .filter((permission) => permission !== 'access.roles.manage' || role.code === 'ADMIN')
                        .map((permission) => (
                          <label key={permission} className={styles.checkbox}>
                            <input
                              type="checkbox"
                              disabled={locked}
                              checked={currentPermissions.includes(permission)}
                              onChange={() => toggleRolePermission(role.code, permission)}
                            />
                            <span>{permissionLabels[permission] ?? permission}</span>
                          </label>
                        ))}
                      {!locked && (
                        <Button
                          size="compact"
                          variant="secondary"
                          disabled={savingId === role.code}
                          onClick={() => void saveRole(role)}
                        >
                          {savingId === role.code ? 'Сохранение...' : 'Сохранить'}
                        </Button>
                      )}
                    </div>
                  </li>
                );
              })}
            </ul>
          </section>
        </div>
      )}
    </ProfileCard>
  );
}

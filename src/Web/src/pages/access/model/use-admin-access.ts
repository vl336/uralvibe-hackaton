import { useEffect, useState } from 'react';
import {
  getAccessRoles,
  getAdminUsers,
  getOrganizations,
  type Organization,
  replaceRolePermissions,
  replaceUserRole,
  type AccessAssignment,
  type AccessRole,
  type AccessRolesCatalog,
  type AdminUser,
} from '@/features/access-admin';
import { useAuth } from '@/features/auth';

export function useAdminAccess() {
  const { getAccessToken } = useAuth();
  const [data, setData] = useState<(AccessRolesCatalog & { users: AdminUser[]; organizations: Organization[] }) | null>(null);
  const [error, setError] = useState('');
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    const controller = new AbortController();
    const { signal } = controller;
    async function load() {
      try {
        const token = await getAccessToken();
        if (signal.aborted) return;
        if (!token) throw new Error('Сессия истекла. Выполните вход повторно.');
        const [users, catalog, organizations] = await Promise.all([
          getAdminUsers(token, signal), getAccessRoles(token, signal), getOrganizations(token, signal),
        ]);
        if (!signal.aborted) setData({ users, organizations, ...catalog });
      } catch {
        if (!signal.aborted) setError('Не удалось загрузить пользователей и роли.');
      }
    }

    void load();
    return () => controller.abort();
  }, [getAccessToken, attempt]);

  function retry() {
    setError('');
    setAttempt((current) => current + 1);
  }

  async function save(userId: string, assignment: AccessAssignment) {
    const token = await getAccessToken();
    if (!token) throw new Error('Сессия истекла. Выполните вход повторно.');
    await replaceUserRole(token, userId, assignment);
    setData((current) => current && {
      ...current,
      users: current.users.map((user) => user.id === userId ? { ...user, ...assignment } : user),
    });
  }

  async function savePermissions(role: AccessRole, permissions: string[]) {
    const token = await getAccessToken();
    if (!token) throw new Error('Сессия истекла. Выполните вход повторно.');
    await replaceRolePermissions(token, role.code, { permissions, dataGrants: role.dataGrants });
    setData((current) => current && {
      ...current,
      roles: current.roles.map((item) => item.code === role.code ? { ...item, permissions } : item),
    });
  }

  return { data, error, retry, save, savePermissions };
}

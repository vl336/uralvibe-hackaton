import { useEffect, useState } from 'react';
import { useAuth } from '@/features/auth';
import { loadAdminAccess, saveAccessAssignment, type AccessAssignment } from '../api/admin-access-api';

export function useAdminAccess() {
  const { getAccessToken } = useAuth();
  const [data, setData] = useState<Awaited<ReturnType<typeof loadAdminAccess>> | null>(null);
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
        const result = await loadAdminAccess(token, signal);
        if (!signal.aborted) setData(result);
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
    await saveAccessAssignment(userId, assignment, token);
    setData((current) => current && {
      ...current,
      users: current.users.map((user) => user.id === userId ? { ...user, ...assignment } : user),
    });
  }

  return { data, error, retry, save };
}

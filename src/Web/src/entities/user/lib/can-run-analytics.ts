import type { User } from '../model/user';

export function canRunAnalytics(user: User) {
  const { access, role } = user;
  if (!access?.permissions.includes('analytics.execute')) return false;
  if (role === 'ADMIN') return true;
  if (role === 'MANAGER') return access.organizationScopes.length > 0;
  return role === 'HR' && (access.allOrganizations || access.organizationScopes.length > 0);
}

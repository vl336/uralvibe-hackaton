export type OrganizationScope = {
  organizationUnitId: number;
  includeChildren: boolean;
};

export type User = {
  id: string;
  email: string;
  name: string;
  role: string;
  permissions: string[];
  allOrganizations: boolean;
  organizationScopes: OrganizationScope[];
  canViewUsage: boolean;
};

const roleLabels: Record<string, string> = {
  ADMIN: 'Администратор',
  HR: 'HR-аналитик',
  MANAGER: 'Руководитель',
  MEMBER: 'Участник',
};

export function formatUserRole(role: string): string {
  return roleLabels[role] ?? role;
}

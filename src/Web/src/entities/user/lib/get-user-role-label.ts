const roleLabels = new Map([
  ['ADMIN', 'Администратор'],
  ['HR', 'HR-аналитик'],
  ['MANAGER', 'Руководитель'],
  ['MEMBER', 'Участник'],
  ['USER', 'Участник'],
]);

export function getUserRoleLabel(role: string): string {
  const normalized = role.trim().toUpperCase();
  return roleLabels.get(normalized) ?? role;
}

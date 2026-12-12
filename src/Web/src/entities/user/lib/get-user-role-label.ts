const roleLabels = new Map([
  ['ADMIN', 'Администратор'],
  ['HR', 'HR-аналитик'],
  ['MANAGER', 'Руководитель'],
  ['MEMBER', 'Участник'],
]);

export function getUserRoleLabel(role: string): string {
  return roleLabels.get(role) ?? role;
}

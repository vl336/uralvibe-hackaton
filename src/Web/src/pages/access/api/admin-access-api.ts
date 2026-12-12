import { z } from 'zod';
import { requestJson, requestVoid } from '@/shared/api';

const scopeSchema = z.object({
  organizationUnitId: z.number().int().positive(),
  includeChildren: z.boolean(),
});

const assignmentSchema = z.object({
  roleCode: z.string(),
  allOrganizations: z.boolean(),
  organizationScopes: z.array(scopeSchema),
});

const userSchema = assignmentSchema.extend({
  id: z.uuid(),
  email: z.string(),
  name: z.string(),
});

const roleSchema = z.object({
  code: z.string(),
  name: z.string(),
  permissions: z.array(z.string()),
});

export type AccessAssignment = z.infer<typeof assignmentSchema>;
export type AdminUser = z.infer<typeof userSchema>;
export type AdminRole = z.infer<typeof roleSchema>;

export async function loadAdminAccess(accessToken: string, signal: AbortSignal) {
  const [users, { roles }] = await Promise.all([
    requestJson('/api/admin/users', { accessToken, signal, schema: z.array(userSchema) }),
    requestJson('/api/admin/roles', { accessToken, signal, schema: z.object({ roles: z.array(roleSchema) }) }),
  ]);
  return { users, roles };
}

export function saveAccessAssignment(userId: string, assignment: AccessAssignment, accessToken: string) {
  return requestVoid(`/api/admin/users/${encodeURIComponent(userId)}/roles`, {
    method: 'PUT',
    body: assignment,
    accessToken,
  });
}

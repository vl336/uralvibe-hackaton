import { z } from 'zod';
import type { OrganizationScope } from '@/entities/user';
import { requestJson, requestVoid } from '@/shared/api';

const organizationScopeSchema = z.object({
  organizationUnitId: z.number().int().positive(),
  includeChildren: z.boolean(),
});

export type AccessAssignment = {
  roleCode: string;
  allOrganizations: boolean;
  organizationScopes: OrganizationScope[];
};

const adminUserSchema = z.object({
  id: z.string().min(1),
  email: z.string().email(),
  name: z.string().min(1),
  roleCode: z.string().min(1),
  allOrganizations: z.boolean(),
  organizationScopes: z.array(organizationScopeSchema),
});

const organizationSchema = z.object({ id: z.number().int().positive(), name: z.string(), path: z.string() });
export type Organization = z.infer<typeof organizationSchema>;

export function getOrganizations(accessToken: string, signal?: AbortSignal): Promise<Organization[]> {
  return requestJson('/api/admin/organizations', { accessToken, signal, schema: z.array(organizationSchema) });
}

const dataGrantSchema = z.object({
  sourceKey: z.string().min(1),
  allowedColumns: z.array(z.string()),
  allowedMetrics: z.array(z.string()),
  operation: z.string().min(1),
});

const accessRoleSchema = z.object({
  code: z.string().min(1),
  name: z.string().min(1),
  permissions: z.array(z.string()),
  dataGrants: z.array(dataGrantSchema),
});

const accessRolesResponseSchema = z.object({
  availablePermissions: z.array(z.string()),
  roles: z.array(accessRoleSchema),
});

export type AdminUser = z.infer<typeof adminUserSchema>;
export type DataGrant = z.infer<typeof dataGrantSchema>;
export type AccessRole = z.infer<typeof accessRoleSchema>;
export type AccessRolesCatalog = z.infer<typeof accessRolesResponseSchema>;

export function getAdminUsers(accessToken: string, signal?: AbortSignal): Promise<AdminUser[]> {
  return requestJson('/api/admin/users', {
    method: 'GET',
    accessToken,
    signal,
    schema: z.array(adminUserSchema),
  });
}

export function getAccessRoles(accessToken: string, signal?: AbortSignal): Promise<AccessRolesCatalog> {
  return requestJson('/api/admin/roles', {
    method: 'GET',
    accessToken,
    signal,
    schema: accessRolesResponseSchema,
  });
}

export function replaceUserRole(
  accessToken: string,
  userId: string,
  payload: AccessAssignment,
): Promise<void> {
  return requestVoid(`/api/admin/users/${encodeURIComponent(userId)}/roles`, {
    method: 'PUT',
    accessToken,
    body: payload,
  });
}

export function replaceRolePermissions(
  accessToken: string,
  roleCode: string,
  payload: {
    permissions: string[];
    dataGrants: DataGrant[];
  },
): Promise<void> {
  return requestVoid(`/api/admin/roles/${encodeURIComponent(roleCode)}/permissions`, {
    method: 'PUT',
    accessToken,
    body: payload,
  });
}

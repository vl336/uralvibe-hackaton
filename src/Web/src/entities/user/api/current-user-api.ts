import { z } from 'zod';
import { requestJson } from '@/shared/api';
import type { User } from '../model/user';

const organizationScopesSchema = z.array(z.object({
  organizationUnitId: z.number().int().positive(),
  includeChildren: z.boolean(),
}));

const currentUserSchema = z.object({
  id: z.string().min(1),
  email: z.string().email(),
  name: z.string().min(1),
  role: z.string().min(1),
  canViewUsage: z.boolean().default(false),
  permissions: z.array(z.string()).optional(),
  allOrganizations: z.boolean().optional(),
  organizationScopes: organizationScopesSchema.optional(),
});

const accountAccessSchema = z.object({
  role: z.object({ permissions: z.array(z.string()) }),
  allOrganizations: z.boolean(),
  organizationScopes: organizationScopesSchema,
});

export async function getCurrentUser(
  accessToken: string,
  signal?: AbortSignal,
): Promise<User> {
  const dto = await requestJson('/api/users/me', {
    accessToken,
    signal,
    schema: currentUserSchema,
  });
  return withAccountAccess(toUser(dto), accessToken, signal);
}

async function withAccountAccess(user: User, accessToken: string, signal?: AbortSignal): Promise<User> {
  if (user.access) return user;

  try {
    const access = await requestJson('/api/users/me/access', { accessToken, signal, schema: accountAccessSchema });
    return {
      ...user,
      access: {
        permissions: access.role.permissions,
        allOrganizations: access.allOrganizations,
        organizationScopes: access.organizationScopes,
      },
    };
  } catch (error) {
    if (signal?.aborted) throw error;
    return user;
  }
}

function toUser(dto: z.infer<typeof currentUserSchema>): User {
  const { permissions, allOrganizations, organizationScopes } = dto;
  return {
    id: dto.id,
    email: dto.email,
    name: dto.name,
    role: dto.role,
    canViewUsage: dto.canViewUsage,
    access: permissions && allOrganizations !== undefined && organizationScopes
      ? { permissions, allOrganizations, organizationScopes }
      : undefined,
  };
}

export async function updateCurrentUserName(name: string, accessToken: string): Promise<User> {
  const dto = await requestJson('/api/users/me', {
    method: 'PATCH',
    body: { name },
    accessToken,
    schema: currentUserSchema,
  });
  return withAccountAccess(toUser(dto), accessToken);
}

import { z } from 'zod';
import { requestJson } from '@/shared/api';
import type { User } from '../model/user';

const currentUserSchema = z.object({
  id: z.string().min(1),
  email: z.string().email(),
  name: z.string().min(1),
  role: z.string().min(1),
  permissions: z.array(z.string()).optional(),
  allOrganizations: z.boolean().optional(),
  organizationScopes: z.array(z.object({
    organizationUnitId: z.number().int().positive(),
    includeChildren: z.boolean(),
  })).optional(),
});

export async function getCurrentUser(
  accessToken: string,
  signal?: AbortSignal,
): Promise<User> {
  const dto = await requestJson('/api/users/me', {
    method: 'GET',
    accessToken,
    signal,
    schema: currentUserSchema,
  });

  const { permissions, allOrganizations, organizationScopes } = dto;
  return {
    id: dto.id,
    email: dto.email,
    name: dto.name,
    role: dto.role,
    access: permissions && allOrganizations !== undefined && organizationScopes
      ? { permissions, allOrganizations, organizationScopes }
      : undefined,
  };
}

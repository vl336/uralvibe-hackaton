import { z } from 'zod';
import { requestJson } from '@/shared/api';

const currentUserAccessSchema = z.object({
  role: z.object({
    code: z.string(),
    name: z.string(),
    permissions: z.array(z.string()),
    dataGrants: z.array(z.object({
      sourceKey: z.string(),
      allowedColumns: z.array(z.string()),
      allowedMetrics: z.array(z.string()),
      operation: z.string(),
    })),
  }),
  allOrganizations: z.boolean(),
  organizationScopes: z.array(z.object({
    organizationUnitId: z.number().int().positive(),
    includeChildren: z.boolean(),
  })),
});

export type CurrentUserAccess = z.infer<typeof currentUserAccessSchema>;

export function getCurrentUserAccess(accessToken: string, signal?: AbortSignal): Promise<CurrentUserAccess> {
  return requestJson('/api/users/me/access', {
    accessToken,
    signal,
    schema: currentUserAccessSchema,
  });
}

import { z } from 'zod';
import { requestJson } from '@/shared/api';
import type { User } from '../model/user';

const currentUserSchema = z.object({
  id: z.string().min(1),
  email: z.string().email(),
  name: z.string().min(1),
  role: z.string().min(1),
  canViewUsage: z.boolean().default(false),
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

  return {
    id: dto.id,
    email: dto.email,
    name: dto.name,
    role: dto.role,
    canViewUsage: dto.canViewUsage,
  };
}

import { z } from 'zod';
import { requestJson } from '@/shared/api';
import type { User } from '../model/user';

const currentUserSchema = z.object({
  id: z.string().min(1),
  email: z.string().email(),
  name: z.string().min(1),
  role: z.string().min(1),
});

export async function getCurrentUser(
  accessToken: string,
  signal?: AbortSignal,
): Promise<User> {
  return requestJson('/api/users/me', {
    accessToken,
    signal,
    schema: currentUserSchema,
  });
}

export async function updateCurrentUserName(name: string, accessToken: string): Promise<User> {
  return requestJson('/api/users/me', {
    method: 'PATCH',
    body: { name },
    accessToken,
    schema: currentUserSchema,
  });
}

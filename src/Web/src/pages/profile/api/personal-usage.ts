import { z } from 'zod';
import { requestJson } from '@/shared/api';

const count = z.number().int().nonnegative();
const schema = z.object({
  from: z.iso.date(),
  through: z.iso.date(),
  totalRequests: count,
  totalTokens: count,
  days: z.array(z.object({ date: z.iso.date(), requests: count, tokens: count })),
});

export type PersonalUsage = z.infer<typeof schema>;

export function getPersonalUsage(accessToken: string, signal: AbortSignal) {
  const { timeZone } = Intl.DateTimeFormat().resolvedOptions();
  const query = new URLSearchParams({ timeZone });
  return requestJson(`/api/usage/me?${query}`, { accessToken, signal, schema });
}

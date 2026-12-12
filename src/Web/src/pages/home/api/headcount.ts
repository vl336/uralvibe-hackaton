import { z } from 'zod';
import { requestJson } from '@/shared/api';

const count = z.number().int().nonnegative();
const headcount = z.object({
  reportDate: z.iso.date(),
  divisions: z.array(z.object({ name: z.string().min(1), count })).min(1),
  months: z.array(z.object({ date: z.iso.date(), count })).min(1),
});

export type HeadcountDashboard = z.infer<typeof headcount>;

export function getHeadcount(accessToken: string, signal: AbortSignal) {
  return requestJson('/api/analytics-agent/headcount', { accessToken, signal, schema: headcount });
}

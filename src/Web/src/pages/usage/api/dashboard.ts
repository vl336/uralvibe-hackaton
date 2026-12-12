import { z } from 'zod';
import { requestJson } from '@/shared/api';

const count = z.number().int().nonnegative();
const ratio = z.number().min(0).max(1).nullish();
const duration = z.number().nonnegative().nullish();
const latency = z.object({ count, p50Ms: duration, p95Ms: duration });

const dashboard = z.object({
  days: count.min(1).max(365),
  from: z.iso.datetime({ offset: true }),
  to: z.iso.datetime({ offset: true }),
  questions: count,
  completed: count,
  clarifications: count,
  failed: count,
  cancelled: count,
  running: count,
  cacheHits: count,
  llmCalls: count,
  judgeCalls: count,
  inputTokens: count,
  outputTokens: count,
  cost: z.number().nonnegative().nullish(),
  costUnit: z.string().nullish(),
  pricedQuestions: count,
  latency: z.object({ all: latency, typical: latency }),
  quality: z.object({
    eligible: count,
    evaluated: count,
    correct: count,
    incorrect: count,
    pending: count,
    failed: count,
    accuracy: ratio,
    coverage: ratio,
  }),
  topics: z.array(z.object({ topic: z.string().min(1), questions: count })),
});

export type UsageDashboard = z.infer<typeof dashboard>;

export function getDashboard(days: number, accessToken: string, signal: AbortSignal) {
  return requestJson(`/api/usage/dashboard?days=${days}`, {
    accessToken,
    signal,
    schema: dashboard,
  });
}

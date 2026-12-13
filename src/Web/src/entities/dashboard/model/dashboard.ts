import { z } from 'zod';
import { chartSpecSchema, chartViewSchema } from '@/shared/ui/charts';

export const sourceSchema = z.object({
  id: z.string(),
  resultId: z.string(),
  question: z.string(),
  title: z.string(),
  kind: z.enum(['chart', 'table', 'kpi']),
  canRefresh: z.boolean().optional(),
  chartSpec: chartSpecSchema.nullish(),
  columns: z.array(z.string()).nullish(),
  rows: z.array(z.record(z.string(), z.unknown())).nullish(),
  truncated: z.boolean().nullish(),
  value: z.string().nullish(),
  unit: z.string().nullish(),
});

const widgetSchema = z.object({
  id: z.string(),
  sourceId: z.string(),
  chartView: chartViewSchema.optional(),
  title: z.string(),
  x: z.number().int().nonnegative(),
  y: z.number().int().nonnegative(),
  w: z.number().int().min(2).max(12),
  h: z.number().int().min(1).max(24),
});

const baseSchema = z.object({
  id: z.string(),
  conversationId: z.string(),
  title: z.string(),
  updatedAt: z.string(),
  version: z.number().int(),
});

export const summarySchema = baseSchema.extend({ widgetCount: z.number().int() });
export const dashboardSchema = baseSchema.extend({
  widgets: z.array(widgetSchema),
  sources: z.array(sourceSchema),
  canEdit: z.boolean(),
  canShare: z.boolean(),
  shareToken: z.string().nullish(),
  reportId: z.string().optional(),
  reportVersion: z.number().int().optional(),
});

export type Dashboard = z.infer<typeof dashboardSchema>;
export type DashboardSummary = z.infer<typeof summarySchema>;
export type DashboardWidget = z.infer<typeof widgetSchema>;
export type DashboardSource = z.infer<typeof sourceSchema>;
export type DashboardDraft = Pick<Dashboard, 'title' | 'widgets' | 'conversationId'>;

const number = new Intl.NumberFormat('ru-RU', { maximumFractionDigits: 4 });

export function formatCell(value: unknown): string {
  if (value == null || value === '') return '—';
  if (typeof value === 'boolean') return value ? 'Да' : 'Нет';
  if (typeof value === 'number') return number.format(value);
  if (typeof value === 'object') return JSON.stringify(value);
  return String(value);
}

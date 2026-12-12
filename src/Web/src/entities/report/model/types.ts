import { z } from 'zod';
import { chartSpecSchema } from '@/shared/ui/charts';

export const reportFilterRuleSchema = z.object({
  column: z.string(),
  operator: z.string(),
  value: z.unknown().nullable().optional(),
});

export const reportSortRuleSchema = z.object({
  column: z.string(),
  direction: z.string(),
});

export const reportViewConfigSchema = z.object({
  dataSetId: z.string(),
  defaultTab: z.string(),
  visibleColumns: z.array(z.string()),
  filters: z.array(reportFilterRuleSchema),
  sorting: z.array(reportSortRuleSchema),
});

export const reportPanelSchema = z.object({
  id: z.string(),
  position: z.number().int(),
  chartSpec: chartSpecSchema,
});

export const reportSnapshotSchema = z.object({
  id: z.string(),
  snapshotNo: z.number().int(),
  columns: z.array(z.string()),
  rows: z.array(z.record(z.string(), z.unknown())),
  truncated: z.boolean(),
  executedSql: z.string().nullable().optional(),
  createdAt: z.string(),
});

export const reportCapabilitiesSchema = z.object({
  canEdit: z.boolean(),
  canRefresh: z.boolean(),
  canShare: z.boolean(),
  canViewSql: z.boolean(),
});

export const reportResponseSchema = z.object({
  id: z.string(),
  title: z.string(),
  panels: z.array(reportPanelSchema),
  status: z.string().default('saved'),
  suggestedTitle: z.string().nullable().optional(),
  sourceText: z.string().default(''),
  defaultTab: z.string().default('text'),
  viewMode: z.string().default('text'),
  chartSpec: chartSpecSchema.nullable().optional(),
  viewConfig: reportViewConfigSchema.nullable().optional(),
  currentSnapshot: reportSnapshotSchema.nullable().optional(),
  executedSql: z.string().nullable().optional(),
  capabilities: reportCapabilitiesSchema.nullable().optional(),
  shareUrl: z.string().nullable().optional(),
  version: z.number().int().default(1),
  createdAt: z.string().nullable().optional(),
  updatedAt: z.string().nullable().optional(),
});

export type ReportFilterRule = z.infer<typeof reportFilterRuleSchema>;
export type ReportSortRule = z.infer<typeof reportSortRuleSchema>;
export type ReportViewConfig = z.infer<typeof reportViewConfigSchema>;
export type ReportPanel = z.infer<typeof reportPanelSchema>;
export type ReportSnapshot = z.infer<typeof reportSnapshotSchema>;
export type ReportCapabilities = z.infer<typeof reportCapabilitiesSchema>;
export type Report = z.infer<typeof reportResponseSchema>;

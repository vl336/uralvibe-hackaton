import { z } from 'zod';
import { chartResponseSchema, chartSpecSchema, chartViewSchema } from '@/shared/ui/charts';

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
  chartOrder: z.array(z.string()).nullish(),
  fullWidthChartIds: z.array(z.string()).nullish(),
  combinedTable: z.boolean().nullish(),
  chartViews: z.record(z.string(), chartViewSchema).nullish(),
});

export const reportPanelSchema = z.object({
  id: z.string(),
  position: z.number().int(),
  chartSpec: chartSpecSchema,
});

export const reportSnapshotSchema = z.object({
  id: z.string(),
  snapshotNo: z.number().int(),
  charts: z.array(chartResponseSchema).nullish(),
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

export const reportSummarySchema = z.object({
  id: z.string(),
  scope: z.enum(['owned', 'shared']),
  title: z.string(),
  author: z.string(),
  updated: z.string(),
  updatedAt: z.string(),
  type: z.enum(['table', 'chart']),
  view: z.string(),
  rows: z.number().int(),
  isFavorite: z.boolean(),
  shareUrl: z.string(),
  capabilities: reportCapabilitiesSchema,
});

export const reportListResponseSchema = z.object({
  items: z.array(reportSummarySchema),
  total: z.number().int(),
  offset: z.number().int(),
  limit: z.number().int(),
  authors: z.array(z.string()),
});

export type ListReportsParams = {
  scope?: 'owned' | 'shared' | 'favorites';
  query?: string;
  author?: string;
  type?: 'all' | 'table' | 'chart';
  favorites?: 'all' | 'only';
  period?: 'all' | '7' | '30' | '90';
  sort?: 'newest' | 'oldest' | 'title' | 'favorites';
  offset?: number;
  limit?: number;
};

export const reportResponseSchema = z.object({
  conversationId: z.string().nullish(),
  id: z.string(),
  title: z.string(),
  panels: z.array(reportPanelSchema),
  status: z.string().default('saved'),
  isFavorite: z.boolean().default(false),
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

export const reportShareLinkSchema = z.object({
  token: z.string(),
  shareUrl: z.string(),
  createdAt: z.string(),
});

export type ReportFilterRule = z.infer<typeof reportFilterRuleSchema>;
export type ReportSortRule = z.infer<typeof reportSortRuleSchema>;
export type ReportViewConfig = z.infer<typeof reportViewConfigSchema>;
export type ReportPanel = z.infer<typeof reportPanelSchema>;
export type ReportSnapshot = z.infer<typeof reportSnapshotSchema>;
export type ReportCapabilities = z.infer<typeof reportCapabilitiesSchema>;
export type ReportSummary = z.infer<typeof reportSummarySchema>;
export type ReportListResponse = z.infer<typeof reportListResponseSchema>;
export type Report = z.infer<typeof reportResponseSchema>;
export type ReportShareLink = z.infer<typeof reportShareLinkSchema>;

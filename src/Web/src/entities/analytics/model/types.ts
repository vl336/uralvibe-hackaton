import { z } from 'zod';
import { chartSpecSchema, type ChartSpec } from '@/shared/ui/charts';

export const chartDataSchema = z.object({
  rows: z.array(z.record(z.string(), z.unknown())),
  truncated: z.boolean(),
});

export const chartResponseSchema = z.object({
  id: z.string(),
  chartSpec: chartSpecSchema,
  data: chartDataSchema,
});

const clarificationOptionsSchema = z.array(z.string().trim())
  .nullish()
  .transform((options) => [...new Set(options?.filter(Boolean))]);

export const completedResponseSchema = z.object({
  conversationId: z.string(),
  resultId: z.string(),
  answer: z.string(),
  needsClarification: z.boolean(),
  clarificationOptions: clarificationOptionsSchema,
  executedSql: z.array(z.string()),
  charts: z.array(chartResponseSchema),
  suggestedReportTitle: z.string().nullable().optional(),
  runId: z.string().nullable().optional(),
  reportId: z.string().nullable().optional(),
  primaryDataSetId: z.string().nullable().optional(),
  chartSpec: chartSpecSchema.nullable().optional(),
});

export const textDeltaEventSchema = z.object({
  text: z.string(),
  round: z.number().int().optional(),
});

export const toolStartedEventSchema = z.object({
  id: z.string(),
  name: z.string(),
});

export const toolCompletedEventSchema = z.object({
  id: z.string(),
  name: z.string(),
  succeeded: z.boolean(),
});

export const streamErrorEventSchema = z.object({
  statusCode: z.number().int(),
  message: z.string(),
});

export const conversationSummarySchema = z.object({
  conversationId: z.string(),
  firstQuestion: z.string(),
  updatedAt: z.string(),
  title: z.string().nullish(),
});

export const conversationChartSchema = z.object({
  id: z.string(),
  chartSpec: chartSpecSchema,
});

export const conversationEntrySchema = z.object({
  position: z.number().int(),
  question: z.string(),
  answer: z.string(),
  needsClarification: z.boolean(),
  clarificationOptions: clarificationOptionsSchema,
  createdAt: z.string(),
  resultId: z.string(),
  executedSql: z.array(z.string()),
  charts: z.array(conversationChartSchema),
  suggestedReportTitle: z.string().nullable().optional(),
  reportId: z.string().nullable().optional(),
});

export const conversationResponseSchema = z.object({
  conversationId: z.string(),
  items: z.array(conversationEntrySchema),
  title: z.string().nullish(),
});

export type ChartData = z.infer<typeof chartDataSchema>;
export type AnalyticsChart = z.infer<typeof chartResponseSchema>;
export type CompletedAnalyticsResult = z.infer<typeof completedResponseSchema>;
export type ConversationSummary = z.infer<typeof conversationSummarySchema>;
export type ConversationEntry = z.infer<typeof conversationEntrySchema>;
export type ConversationHistory = z.infer<typeof conversationResponseSchema>;

export type ChatMessage = {
  id: string;
  role: 'user' | 'assistant';
  text: string;
  needsClarification?: boolean;
  clarificationOptions?: string[];
  resultId?: string;
  executedSql?: string[];
  charts?: Array<{ id: string; chartSpec: ChartSpec; data?: ChartData }>;
  suggestedReportTitle?: string | null;
  reportId?: string | null;
  createdAt?: string;
};

export type AnalyticsStreamCallbacks = {
  onTextDelta?: (text: string) => void;
  onToolStarted?: (tool: { id: string; name: string }) => void;
  onToolCompleted?: (tool: { id: string; name: string; succeeded: boolean }) => void;
  onCompleted?: (result: CompletedAnalyticsResult) => void;
  onError?: (error: { statusCode: number; message: string }) => void;
};

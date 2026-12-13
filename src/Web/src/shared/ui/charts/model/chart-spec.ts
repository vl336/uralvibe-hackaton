import { z } from 'zod';

export const chartTypeSchema = z.enum(['bar', 'line', 'area', 'donut']);
export const chartOrientationSchema = z.enum(['horizontal', 'vertical']);
export const chartViewSchema = z.enum(['bar', 'horizontal-bar', 'line', 'area', 'donut', 'pie']);

export const chartSeriesSchema = z.object({
  dataKey: z.string(),
  label: z.string(),
  unit: z.string().nullable().optional(),
});

export const chartSpecSchema = z.object({
  version: z.number().int(),
  type: chartTypeSchema,
  title: z.string(),
  categoryKey: z.string(),
  series: z.array(chartSeriesSchema),
  orientation: chartOrientationSchema.nullable().optional(),
  subtitle: z.string().nullable().optional(),
  partsOfWhole: z.boolean().nullish(),
});

export const chartDataSchema = z.object({
  rows: z.array(z.record(z.string(), z.unknown())),
  truncated: z.boolean(),
});

export const chartResponseSchema = z.object({
  id: z.string(),
  chartSpec: chartSpecSchema,
  data: chartDataSchema,
});

export type ChartType = z.infer<typeof chartTypeSchema>;
export type ChartView = z.infer<typeof chartViewSchema>;
export type ChartOrientation = z.infer<typeof chartOrientationSchema>;
export type ChartSeries = z.infer<typeof chartSeriesSchema>;
export type ChartSpec = z.infer<typeof chartSpecSchema>;
export type ChartRow = Record<string, unknown>;

export type DonutSummary = {
  value: string;
  caption: string;
  colors: readonly string[];
};

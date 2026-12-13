import type { AnalyticsChart } from '@/entities/analytics';
import type { WorkbookSheet } from '@/features/export-result';
import type { ChartRow } from '@/shared/ui/charts';

export function inferColumns(rows: readonly ChartRow[]): string[] {
  const keys = new Set<string>();
  for (const row of rows) {
    for (const key of Object.keys(row)) {
      keys.add(key);
    }
  }
  return Array.from(keys);
}

export function toExportCell(value: unknown): string | number | boolean | null {
  if (value == null) return null;
  if (typeof value === 'string' || typeof value === 'boolean') return value;
  if (typeof value === 'number' && Number.isFinite(value)) return value;
  return typeof value === 'object' ? JSON.stringify(value) ?? null : String(value);
}

export function reportSheets(
  charts: readonly AnalyticsChart[],
  primaryId: string | undefined,
  visibleColumns: readonly string[],
): WorkbookSheet[] {
  return charts.map(({ id, chartSpec, data }) => {
    const available = inferColumns(data.rows);
    if (!available.length) available.push(chartSpec.categoryKey, ...chartSpec.series.map((series) => series.dataKey));
    const selected = id === primaryId ? visibleColumns.filter((column) => available.includes(column)) : [];
    const columns = selected.length ? selected : available;
    return {
      title: chartSpec.title,
      subtitle: chartSpec.subtitle,
      columns,
      rows: data.rows.map((row) => columns.map((key) => toExportCell(row[key]))),
    };
  });
}

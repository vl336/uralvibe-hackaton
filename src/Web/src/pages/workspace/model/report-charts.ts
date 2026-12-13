import type { AnalyticsChart } from '@/entities/analytics';
import type { Report } from '@/entities/report';
import type { ChartRow } from '@/shared/ui/charts';

export function isGradeCategory(categoryKey: string): boolean {
  const names = categoryKey.replace(/([a-z])([A-Z])/g, '$1_$2').toLowerCase().split(/[^\p{L}\p{N}]+/u);
  return names.includes('grade') || names.includes('грейд');
}

export function reportCharts(report: Report | null, completed: AnalyticsChart[]): AnalyticsChart[] {
  if (!report) return completed;
  const snapshot = report.currentSnapshot;
  if (snapshot?.charts?.length) return snapshot.charts;

  // В старом снимке есть только строки основного графика.
  const chartSpec = report.chartSpec ?? report.panels[0]?.chartSpec;
  if (!chartSpec || !snapshot) return [];
  return [{ id: report.id, chartSpec, data: { rows: snapshot.rows, truncated: snapshot.truncated } }];
}

export function orderCharts(charts: AnalyticsChart[], order?: string[] | null): AnalyticsChart[] {
  if (!order?.length || charts.length < 2) return charts;
  const remaining = new Map(charts.map((chart) => [chart.id, chart]));
  const sorted: AnalyticsChart[] = [];
  for (const id of order) {
    const chart = remaining.get(id);
    if (chart) {
      sorted.push(chart);
      remaining.delete(id);
    }
  }
  return [...sorted, ...remaining.values()];
}

export function filterRows(rows: ChartRow[], column: string, value: string): ChartRow[] {
  const needle = value.trim().toLowerCase();
  if (!column || !needle || !rows.some((row) => Object.hasOwn(row, column))) return rows;
  return rows.filter((row) => {
    const cell = row[column];
    return cell != null && String(cell).toLowerCase().includes(needle);
  });
}

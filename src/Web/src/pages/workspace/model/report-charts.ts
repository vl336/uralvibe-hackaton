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

function canFilter(rows: ChartRow[], column: string): boolean {
  return rows.some((row) => Object.hasOwn(row, column));
}

export function filterRows(rows: ChartRow[], column: string, value: string): ChartRow[] {
  const needle = value.trim().toLowerCase();
  if (!column || !needle || !canFilter(rows, column)) return rows;
  return rows.filter((row) => {
    const cell = row[column];
    return cell != null && String(cell).toLowerCase().includes(needle);
  });
}

export function filterChart(chart: AnalyticsChart, column: string, value: string): AnalyticsChart {
  if (!column || !value.trim()) return chart;
  if (canFilter(chart.data.rows, column)) {
    const rows = filterRows(chart.data.rows, column, value);
    return { ...chart, data: { ...chart.data, rows } };
  }

  const warning = `Фильтр не применён. В данных нет столбца «${column}».`;
  const subtitle = [warning, chart.chartSpec.subtitle].filter(Boolean).join(' ');
  return { ...chart, chartSpec: { ...chart.chartSpec, subtitle } };
}

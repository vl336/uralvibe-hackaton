import { getCategoryOrder, toChartNumber } from './chart-format.ts';
import type { ChartRow, ChartSpec, ChartView } from './chart-spec.ts';

export const chartViewLabels: Record<ChartView, string> = {
  bar: 'Вертикальные столбцы',
  'horizontal-bar': 'Горизонтальные столбцы',
  line: 'Линия',
  area: 'График с заливкой',
  donut: 'Кольцевая диаграмма',
  pie: 'Круговая диаграмма',
};

export function getChartViews(
  spec: ChartSpec, rows: readonly ChartRow[], truncated: boolean, numericCategoryOrder = false,
): ChartView[] {
  const views: ChartView[] = ['bar', 'horizontal-bar'];
  const categories = rows.map((row) => String(row[spec.categoryKey] ?? '').trim());
  const positions = getCategoryOrder(categories, numericCategoryOrder);
  const hasOrderedAxis = positions !== null && new Set(positions).size === positions.length;
  if (spec.type === 'line' || spec.type === 'area' || hasOrderedAxis) views.push('line', 'area');

  if (spec.series.length === 1 && (spec.type === 'donut' || (spec.partsOfWhole && !truncated))) {
    const values = rows.map((row) => toChartNumber(row[spec.series[0].dataKey]));
    const canUseSlices = values.some((value) => value !== null && value > 0)
      && values.every((value) => value === null || value >= 0);
    const hasCompleteCategories = values.every((value) => value !== null)
      && categories.every(Boolean) && new Set(categories).size === categories.length;
    if (canUseSlices && (spec.type === 'donut' || hasCompleteCategories)) views.push('donut', 'pie');
  }
  return views;
}

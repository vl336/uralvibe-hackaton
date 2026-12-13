import { hasNumericData, prepareCartesianRows, prepareDonutData, shouldUseHorizontalBar } from './chart-adaptation.ts';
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

export function getChartViewMenu(
  chartViews: readonly ChartView[] | undefined, chartKind: ChartView, onChartViewChange?: (view: ChartView) => void,
) {
  return chartViews && chartViews.length > 1 && onChartViewChange ? [{
    id: 'chart-type',
    label: 'Тип графика',
    items: chartViews.map((view) => ({
      id: view,
      label: chartViewLabels[view],
      selected: view === chartKind,
      onSelect: () => { if (view !== chartKind) onChartViewChange(view); },
    })),
  }] : [];
}

// Меню карточки находится вне ChartRenderer. Учитываем автоматическую ориентацию и замену кольца столбцами.
export function getChartViewMenuForData(
  spec: ChartSpec, rows: readonly ChartRow[], truncated: boolean, numericCategoryOrder: boolean,
  view: ChartView | undefined, onChange: (view: ChartView) => void,
) {
  if (!hasNumericData(rows, spec.series)) return [];
  const views = getChartViews(spec, rows, truncated, numericCategoryOrder);
  if (view && views.includes(view)) return getChartViewMenu(views, view, onChange);

  const horizontal = (spec.type === 'bar' && shouldUseHorizontalBar(spec, prepareCartesianRows(rows, spec).data))
    || (spec.type === 'donut' && prepareDonutData(rows, spec).kind === 'bar-fallback');
  return getChartViewMenu(views, horizontal ? 'horizontal-bar' : spec.type, onChange);
}

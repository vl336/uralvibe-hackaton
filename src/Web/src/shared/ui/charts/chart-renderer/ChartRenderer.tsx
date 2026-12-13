import { useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { CartesianChart } from '../cartesian-chart/CartesianChart';
import { ChartExportMenu } from '../chart-export-menu/ChartExportMenu';
import { ChartLegend } from '../chart-legend/ChartLegend';
import { useChartVisibility } from '../chart-legend/use-chart-visibility';
import { DonutChart } from '../donut-chart/DonutChart';
import {
  computeHorizontalBarHeight,
  DISPLAY_CATEGORY_KEY,
  getSeriesColor,
  hasNumericData,
  prepareCartesianRows,
  prepareDonutBarRows,
  prepareDonutData,
  shouldUseHorizontalBar,
  visibleChartSeries,
} from '../model/chart-adaptation';
import type { ChartRow, ChartSpec, ChartView, DonutSummary } from '../model/chart-spec';
import { getChartViews } from '../model/chart-views';
import styles from './ChartRenderer.module.css';

type Props = {
  spec: ChartSpec;
  rows: readonly ChartRow[];
  hideTitle?: boolean;
  titleContent?: ReactNode;
  donutSummary?: DonutSummary;
  truncated?: boolean;
  numericCategoryOrder?: boolean;
  chartView?: ChartView;
  onChartViewChange?: (view: ChartView) => void;
};

function usePrefersReducedMotion(): boolean {
  const [reduced, setReduced] = useState(() =>
    typeof window !== 'undefined' &&
    typeof window.matchMedia === 'function' &&
    window.matchMedia('(prefers-reduced-motion: reduce)').matches,
  );

  useEffect(() => {
    if (typeof window === 'undefined' || typeof window.matchMedia !== 'function') {
      return;
    }
    const mq = window.matchMedia('(prefers-reduced-motion: reduce)');
    const onChange = () => setReduced(mq.matches);
    mq.addEventListener('change', onChange);
    return () => mq.removeEventListener('change', onChange);
  }, []);

  return reduced;
}

export function ChartRenderer({
  spec, rows, hideTitle = false, titleContent, donutSummary, truncated = false,
  numericCategoryOrder = false, chartView, onChartViewChange,
}: Props) {
  const [localView, setLocalView] = useState<ChartView>();
  const chartRef = useRef<HTMLDivElement>(null);
  const prefersReducedMotion = usePrefersReducedMotion();
  const visibility = useChartVisibility();
  const donutVisibility = useChartVisibility();
  const { isVisible } = visibility;

  const isKnownType =
    spec.type === 'bar' ||
    spec.type === 'line' ||
    spec.type === 'area' ||
    spec.type === 'donut';

  const hasNumbers = useMemo(
    () => isKnownType && rows.length > 0 && spec.series.length > 0 && hasNumericData(rows, spec.series),
    [isKnownType, rows, spec.series],
  );

  const chartViews = useMemo(
    () => hasNumbers && !donutSummary ? getChartViews(spec, rows, truncated, numericCategoryOrder) : [],
    [hasNumbers, donutSummary, spec, rows, truncated, numericCategoryOrder],
  );
  const requestedView = onChartViewChange ? chartView : chartView ?? localView;
  const selectedView = requestedView && chartViews.includes(requestedView) ? requestedView : undefined;
  const radial = selectedView ? selectedView === 'donut' || selectedView === 'pie' : spec.type === 'donut';
  const donut = useMemo(() => {
    if (!hasNumbers || !radial) {
      return null;
    }
    return prepareDonutData(rows, spec, {
      donutColors: donutSummary?.colors,
      forcePie: selectedView === 'donut' || selectedView === 'pie',
      isSummary: Boolean(donutSummary),
    });
  }, [hasNumbers, radial, spec, rows, donutSummary, selectedView]);

  const view = selectedView ?? spec.type;
  const cartesianKind = view === 'line' || view === 'area' ? view : 'bar';
  const showBarFromDonut = spec.type === 'donut' && cartesianKind === 'bar' && donut?.kind !== 'pie';

  const series = useMemo(
    () => visibleChartSeries(spec.type === 'donut' ? spec.series.slice(0, 1) : spec.series, isVisible),
    [spec.type, spec.series, isVisible],
  );
  const cartesian = useMemo(() => {
    if (!hasNumbers) {
      return null;
    }
    if (showBarFromDonut && series.length > 0) {
      return prepareDonutBarRows(rows, spec);
    }
    return prepareCartesianRows(rows, { ...spec, type: cartesianKind, series }, numericCategoryOrder);
  }, [hasNumbers, showBarFromDonut, rows, spec, series, cartesianKind, numericCategoryOrder]);

  if (!hasNumbers || !cartesian) {
    const message = !isKnownType
      ? 'Неизвестный тип графика.'
      : rows.length === 0 || spec.series.length === 0
        ? 'Нет данных для построения графика.'
        : 'Нет числовых данных для построения графика.';
    return (
      <div className={styles.root}>
        {!hideTitle && <h2 className={styles.title}>{titleContent ?? spec.title}</h2>}
        <p className={styles.empty}>{message}</p>
      </div>
    );
  }

  let statusNote: string | null = null;
  if (!donutSummary && donut) {
    if (donut.kind === 'bar-fallback') {
      statusNote =
        donut.reason === 'too-many-categories'
          ? 'Показано как столбчатая диаграмма (много категорий).'
          : 'Показано как столбчатая диаграмма (неподходящие значения для круга).';
    } else if (donut.groupedOtherCount > 0) {
      statusNote = `Топ-6 категорий; ещё ${donut.groupedOtherCount} объединены в «Прочее».`;
    }
  }

  const showHeader = !hideTitle && Boolean(titleContent || spec.title || spec.subtitle || statusNote);
  const pie = donut?.kind === 'pie' ? donut : null;
  const horizontal = selectedView === 'horizontal-bar' || (!selectedView
    && (showBarFromDonut || (spec.type === 'bar' && shouldUseHorizontalBar(spec, cartesian.data))));
  const chartKind = pie ? selectedView === 'pie' ? 'pie' : 'donut' : horizontal ? 'horizontal-bar' : cartesianKind;
  const pieSlices = pie?.slices.filter(({ id }) => donutVisibility.isVisible(id));
  const canShowCartesian = series.length > 0 && hasNumericData(cartesian.data, series);
  const exportSeries = pie ? spec.series.slice(0, 1) : series;
  const exportRows = pieSlices
    ? pieSlices.map(({ name, value }) => [name, value])
    : canShowCartesian
      ? cartesian.data.map((row) => [row[DISPLAY_CATEGORY_KEY], ...series.map(({ dataKey }) => row[dataKey] ?? null)])
      : [];

  return (
    <div className={styles.root} ref={chartRef}>
      <header className={styles.header}>
        <div className={styles.headerRow}>
          {showHeader && (
            <div className={styles.titles}>
              {(spec.title || titleContent) && <h2 className={styles.title}>{titleContent ?? spec.title}</h2>}
              {spec.subtitle && <p className={styles.subtitle}>{spec.subtitle}</p>}
            </div>
          )}
          <div className={styles.actions} data-png-exclude="">
            {(exportRows.length > 0 || chartViews.length > 1) && (
              <ChartExportMenu
                target={chartRef}
                title={spec.title}
                chartKind={chartKind}
                colors={pieSlices?.map(({ color }) => color) ?? series.map(({ styleIndex }) => getSeriesColor(styleIndex))}
                columns={['Категория', ...exportSeries.map(({ label }) => label)]}
                rows={exportRows}
                chartViews={chartViews}
                onChartViewChange={onChartViewChange ?? setLocalView}
              />
            )}
          </div>
        </div>
        {showHeader && statusNote && <p className={styles.note}>{statusNote}</p>}
      </header>

      {pie ? (
        <DonutChart
          slices={pie.slices}
          visibility={donutVisibility}
          series={spec.series}
          donutSummary={donutSummary}
          solid={selectedView === 'pie'}
          prefersReducedMotion={prefersReducedMotion}
        />
      ) : !canShowCartesian ? (
        <p
          className={styles.hiddenSeries}
          style={horizontal ? { blockSize: computeHorizontalBarHeight(cartesian.data.length) } : undefined}
          role="status"
        >
          {series.length === 0 ? 'Выберите ряд в легенде' : 'В выбранных рядах нет числовых данных'}
        </p>
      ) : (
        <CartesianChart
          kind={cartesianKind}
          horizontal={horizontal}
          data={cartesian.data}
          series={series}
          labelMap={cartesian.labelMap}
          hasNegative={cartesian.hasNegative}
          hasPositive={cartesian.hasPositive}
          prefersReducedMotion={prefersReducedMotion}
        />
      )}
      {!pie && spec.type !== 'donut' && spec.series.length > 1 && (
        <ChartLegend variant="series" series={spec.series} visibility={visibility} />
      )}
    </div>
  );
}

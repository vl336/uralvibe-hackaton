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
import type { ChartRow, ChartSpec, DonutSummary } from '../model/chart-spec';
import styles from './ChartRenderer.module.css';

type Props = {
  spec: ChartSpec;
  rows: readonly ChartRow[];
  hideTitle?: boolean;
  hideActions?: boolean;
  disableAnimation?: boolean;
  fitContainer?: boolean;
  titleContent?: ReactNode;
  donutSummary?: DonutSummary;
};

type DonutOverride = 'auto' | 'pie' | 'bar';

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
  spec, rows, hideTitle = false, titleContent, donutSummary, fitContainer, hideActions, disableAnimation,
}: Props) {
  const [donutOverride, setDonutOverride] = useState<DonutOverride>('auto');
  const chartRef = useRef<HTMLDivElement>(null);
  const prefersReducedMotion = usePrefersReducedMotion() || Boolean(disableAnimation);
  const visibility = useChartVisibility();
  const donutVisibility = useChartVisibility();
  const { isVisible } = visibility;

  useEffect(() => {
    setDonutOverride('auto');
  }, [spec, rows]);

  const isKnownType =
    spec.type === 'bar' ||
    spec.type === 'line' ||
    spec.type === 'area' ||
    spec.type === 'donut';

  const hasNumbers = useMemo(
    () => isKnownType && rows.length > 0 && spec.series.length > 0 && hasNumericData(rows, spec.series),
    [isKnownType, rows, spec.series],
  );

  const donut = useMemo(() => {
    if (!hasNumbers || spec.type !== 'donut') {
      return null;
    }
    return prepareDonutData(rows, spec, {
      donutColors: donutSummary?.colors,
      forcePie: donutOverride === 'pie',
      isSummary: Boolean(donutSummary),
    });
  }, [hasNumbers, spec, rows, donutSummary, donutOverride]);

  const showBarFromDonut =
    spec.type === 'donut' &&
    !donutSummary &&
    (donutOverride === 'bar' || donut?.kind === 'bar-fallback');

  const series = useMemo(
    () => visibleChartSeries(spec.type === 'donut' ? spec.series.slice(0, 1) : spec.series, isVisible),
    [spec.type, spec.series, isVisible],
  );
  const cartesian = useMemo(() => {
    if (!hasNumbers) {
      return null;
    }
    if (showBarFromDonut) {
      return prepareDonutBarRows(rows, spec);
    }
    return prepareCartesianRows(rows, { ...spec, series });
  }, [hasNumbers, showBarFromDonut, rows, spec, series]);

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

  const canToggleDonutView =
    spec.type === 'donut' &&
    !donutSummary &&
    (donut?.kind === 'pie'
      ? donut.canSwitchToBar
      : donut?.kind === 'bar-fallback' && donut.canSwitchToPie);

  let statusNote: string | null = null;
  if (spec.type === 'donut' && !donutSummary && donut) {
    if (donut.kind === 'bar-fallback') {
      statusNote =
        donut.reason === 'too-many-categories'
          ? 'Показано как столбчатая диаграмма (много категорий).'
          : 'Показано как столбчатая диаграмма (неподходящие значения для круга).';
    } else if (showBarFromDonut) {
      statusNote = 'Показано как столбчатая диаграмма.';
    } else if (donut.groupedOtherCount > 0) {
      statusNote = `Топ-6 категорий; ещё ${donut.groupedOtherCount} объединены в «Прочее».`;
    }
  }

  const showHeader = !hideTitle && Boolean(titleContent || spec.title || spec.subtitle || canToggleDonutView);
  const pie = !showBarFromDonut && donut?.kind === 'pie' ? donut : null;
  const horizontal = showBarFromDonut || (spec.type === 'bar' && shouldUseHorizontalBar(spec, cartesian.data));
  const chartKind = pie ? 'donut' : horizontal ? 'horizontal-bar' : spec.type;
  const pieSlices = pie?.slices.filter(({ id }) => donutVisibility.isVisible(id));
  const canShowCartesian = series.length > 0 && hasNumericData(cartesian.data, series);
  const exportSeries = pie ? spec.series.slice(0, 1) : series;
  const exportRows = pieSlices
    ? pieSlices.map(({ name, value }) => [name, value])
    : cartesian.data.map((row) => [row[DISPLAY_CATEGORY_KEY], ...series.map(({ dataKey }) => row[dataKey] ?? null)]);

  return (
    <div className={styles.root} ref={chartRef} data-fit={fitContainer}>
      {(showHeader || !hideActions) && <header className={styles.header}>
        <div className={styles.headerRow}>
          {showHeader && (
            <div className={styles.titles}>
              {(spec.title || titleContent) && <h2 className={styles.title}>{titleContent ?? spec.title}</h2>}
              {spec.subtitle && <p className={styles.subtitle}>{spec.subtitle}</p>}
            </div>
          )}
          {!hideActions && <div className={styles.actions} data-png-exclude="">
            {showHeader && canToggleDonutView && (
              <button
                type="button"
                className={styles.modeToggle}
                onClick={() =>
                  setDonutOverride(showBarFromDonut ? 'pie' : 'bar')
                }
              >
                {showBarFromDonut ? 'Круговая (топ-6)' : 'Столбцы'}
              </button>
            )}
            {(pieSlices ? pieSlices.length > 0 : canShowCartesian) && (
              <ChartExportMenu
                target={chartRef}
                title={spec.title}
                chartKind={chartKind}
                colors={pieSlices?.map(({ color }) => color) ?? series.map(({ styleIndex }) => getSeriesColor(styleIndex))}
                columns={['Категория', ...exportSeries.map(({ label }) => label)]}
                rows={exportRows}
              />
            )}
          </div>}
        </div>
        {showHeader && statusNote && <p className={styles.note}>{statusNote}</p>}
      </header>}

      {pie ? (
        <DonutChart
          slices={pie.slices}
          visibility={donutVisibility}
          series={spec.series}
          donutSummary={donutSummary}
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
          kind={spec.type === 'donut' ? 'bar' : spec.type}
          horizontal={horizontal}
          data={cartesian.data}
          series={series}
          labelMap={cartesian.labelMap}
          hasNegative={cartesian.hasNegative}
          hasPositive={cartesian.hasPositive}
          prefersReducedMotion={prefersReducedMotion}
        />
      )}
      {spec.type !== 'donut' && spec.series.length > 1 && (
        <ChartLegend variant="series" series={spec.series} visibility={visibility} />
      )}
    </div>
  );
}

import { useEffect, useMemo, useRef, useState } from 'react';
import { CartesianChart } from '../cartesian-chart/CartesianChart';
import { ChartPngExport } from '../chart-png-export/ChartPngExport';
import { DonutChart } from '../donut-chart/DonutChart';
import {
  hasNumericData,
  prepareCartesianRows,
  prepareDonutBarRows,
  prepareDonutData,
  shouldUseHorizontalBar,
} from '../model/chart-adaptation';
import type { ChartRow, ChartSpec, DonutSummary } from '../model/chart-spec';
import styles from './ChartRenderer.module.css';

type Props = {
  spec: ChartSpec;
  rows: readonly ChartRow[];
  hideTitle?: boolean;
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

export function ChartRenderer({ spec, rows, hideTitle = false, donutSummary }: Props) {
  const [donutOverride, setDonutOverride] = useState<DonutOverride>('auto');
  const chartRef = useRef<HTMLDivElement>(null);
  const prefersReducedMotion = usePrefersReducedMotion();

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

  const cartesian = useMemo(() => {
    if (!hasNumbers) {
      return null;
    }
    if (showBarFromDonut) {
      return prepareDonutBarRows(rows, spec);
    }
    return prepareCartesianRows(rows, spec);
  }, [hasNumbers, showBarFromDonut, rows, spec]);

  if (!isKnownType) {
    return (
      <div className={styles.root}>
        <p className={styles.empty}>Неизвестный тип графика.</p>
      </div>
    );
  }

  if (rows.length === 0 || spec.series.length === 0) {
    return (
      <div className={styles.root}>
        <p className={styles.empty}>Нет данных для построения графика.</p>
      </div>
    );
  }

  if (!hasNumbers || !cartesian) {
    return (
      <div className={styles.root}>
        <p className={styles.empty}>Нет числовых данных для построения графика.</p>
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

  const showHeader = !hideTitle && Boolean(spec.title || spec.subtitle || canToggleDonutView);

  return (
    <div className={styles.root} ref={chartRef}>
      {showHeader && (
        <header className={styles.header}>
          <div className={styles.headerRow}>
            <div className={styles.titles}>
              {spec.title && <h2 className={styles.title}>{spec.title}</h2>}
              {spec.subtitle && <p className={styles.subtitle}>{spec.subtitle}</p>}
            </div>
            {canToggleDonutView && (
              <button
                type="button"
                className={styles.modeToggle}
                data-png-exclude=""
                onClick={() =>
                  setDonutOverride(showBarFromDonut ? 'pie' : 'bar')
                }
              >
                {showBarFromDonut ? 'Круговая (топ-6)' : 'Столбцы'}
              </button>
            )}
          </div>
          {statusNote && <p className={styles.note}>{statusNote}</p>}
        </header>
      )}

      {spec.type === 'donut' && !showBarFromDonut && donut?.kind === 'pie' ? (
        <DonutChart
          slices={donut.slices}
          total={donut.total}
          series={spec.series}
          donutSummary={donutSummary}
          prefersReducedMotion={prefersReducedMotion}
        />
      ) : (
        <CartesianChart
          kind={spec.type === 'donut' ? 'bar' : spec.type}
          horizontal={
            spec.type === 'donut'
              ? true
              : spec.type === 'bar'
                ? shouldUseHorizontalBar(spec, cartesian.data)
                : false
          }
          data={cartesian.data}
          series={spec.type === 'donut' ? spec.series.slice(0, 1) : spec.series}
          labelMap={cartesian.labelMap}
          hasNegative={cartesian.hasNegative}
          hasPositive={cartesian.hasPositive}
          prefersReducedMotion={prefersReducedMotion}
        />
      )}
      <ChartPngExport target={chartRef} title={spec.title} />
    </div>
  );
}

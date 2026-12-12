import { formatChartNumber, formatPercent, toChartNumber } from '../model/chart-adaptation';
import type { ChartSeries } from '../model/chart-spec';
import styles from './ChartTooltip.module.css';

type TooltipPayloadItem = {
  dataKey?: string | number;
  name?: string;
  value?: unknown;
  color?: string;
  payload?: {
    color?: string;
    name?: string;
    share?: number;
  };
};

type Props = {
  active?: boolean;
  payload?: readonly TooltipPayloadItem[];
  label?: string | number;
  series: readonly ChartSeries[];
  labelMap?: ReadonlyMap<string, string>;
  isDonut?: boolean;
  donutTotal?: number;
};

export function ChartTooltip({
  active,
  payload,
  label,
  series,
  labelMap,
  isDonut = false,
  donutTotal = 0,
}: Props) {
  if (!active || !payload || payload.length === 0) {
    return null;
  }

  const rawLabel = label != null ? String(label) : payload[0]?.name ?? '';
  const heading = isDonut
    ? payload[0]?.payload?.name ?? rawLabel
    : labelMap?.get(rawLabel) ?? rawLabel;

  const seriesByKey = new Map(series.map((s) => [s.dataKey, s]));

  return (
    <div className={styles.tooltip}>
      {heading && <p className={styles.heading}>{heading}</p>}
      <ul className={styles.list}>
        {payload.map((entry, idx) => {
          const num = toChartNumber(entry.value);
          if (num === null) {
            return null;
          }
          const dataKey = entry.dataKey != null ? String(entry.dataKey) : '';
          const matchedSeries = isDonut ? series[0] : seriesByKey.get(dataKey);
          const itemLabel = isDonut
            ? matchedSeries?.label ?? 'Значение'
            : matchedSeries?.label ?? entry.name ?? dataKey;
          const color = entry.payload?.color ?? entry.color ?? 'var(--chart-series-01)';
          const formattedValue = formatChartNumber(num, matchedSeries?.unit);
          const share =
            isDonut && donutTotal > 0
              ? entry.payload?.share ?? num / donutTotal
              : null;

          return (
            <li key={`${dataKey}-${idx}`} className={styles.item}>
              <span className={styles.swatch} style={{ backgroundColor: color }} aria-hidden="true" />
              <span className={styles.name}>{itemLabel}</span>
              <span className={styles.value}>
                {formattedValue}
                {share !== null && <span className={styles.share}> ({formatPercent(share)})</span>}
              </span>
            </li>
          );
        })}
      </ul>
    </div>
  );
}

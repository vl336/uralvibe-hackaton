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

  const seriesByKey = new Map(series.map((s) => [s.dataKey, s]));
  const items = payload
    .map((entry, idx) => {
      const num = toChartNumber(entry.value);
      if (num === null) {
        return null;
      }
      const dataKey = entry.dataKey != null ? String(entry.dataKey) : '';
      const matchedSeries = isDonut ? series[0] : seriesByKey.get(dataKey);
      if (!isDonut && !matchedSeries) return null;
      const itemLabel = isDonut
        ? matchedSeries?.label ?? 'Значение'
        : matchedSeries?.label ?? entry.name ?? dataKey;
      const color = entry.payload?.color ?? entry.color ?? 'var(--chart-series-01)';
      const formattedValue = formatChartNumber(num, matchedSeries?.unit);
      const share =
        isDonut && donutTotal > 0
          ? entry.payload?.share ?? num / donutTotal
          : null;

      return {
        key: `${dataKey}-${idx}`,
        color,
        itemLabel,
        formattedValue,
        share,
      };
    })
    .filter((item): item is NonNullable<typeof item> => item !== null);

  if (items.length === 0) {
    return null;
  }

  const rawLabel = label != null ? String(label) : payload[0]?.name ?? '';
  const heading = isDonut
    ? payload[0]?.payload?.name ?? rawLabel
    : labelMap?.get(rawLabel) ?? rawLabel;

  return (
    <div className={styles.tooltip}>
      {heading && <p className={styles.heading}>{heading}</p>}
      <ul className={styles.list}>
        {items.map((item) => (
          <li key={item.key} className={styles.item}>
            <span className={styles.swatch} style={{ backgroundColor: item.color }} aria-hidden="true" />
            <span className={styles.name}>{item.itemLabel}</span>
            <span className={styles.value}>
              {item.formattedValue}
              {item.share !== null && <span className={styles.share}> ({formatPercent(item.share)})</span>}
            </span>
          </li>
        ))}
      </ul>
    </div>
  );
}

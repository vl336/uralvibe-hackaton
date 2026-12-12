import {
  formatChartNumber,
  formatPercent,
  getSeriesColor,
  type DonutSlice,
} from '../model/chart-adaptation';
import type { ChartSeries } from '../model/chart-spec';
import styles from './ChartLegend.module.css';

type DonutLegendProps = {
  variant: 'donut';
  slices: readonly DonutSlice[];
  unit?: string | null;
};

type SeriesLegendProps = {
  variant: 'series';
  series: readonly ChartSeries[];
};

type Props = DonutLegendProps | SeriesLegendProps;

export function ChartLegend(props: Props) {
  if (props.variant === 'series') {
    return (
      <ul className={styles.seriesList} aria-label="Легенда графика">
        {props.series.map((s, index) => (
          <li key={s.dataKey} className={styles.seriesItem}>
            <span
              className={styles.swatch}
              style={{ backgroundColor: getSeriesColor(index) }}
              aria-hidden="true"
            />
            <span>{s.unit ? `${s.label} (${s.unit})` : s.label}</span>
          </li>
        ))}
      </ul>
    );
  }

  return (
    <ul className={styles.donutList} aria-label="Категории диаграммы">
      {props.slices.map((slice) => (
        <li key={slice.name} className={styles.donutItem}>
          <span
            className={styles.swatch}
            style={{ backgroundColor: slice.color }}
            aria-hidden="true"
          />
          <span className={styles.donutName} title={slice.name}>
            {slice.name}
          </span>
          <span className={styles.donutValue}>
            {formatChartNumber(slice.value, props.unit)}
          </span>
          <span className={styles.donutShare}>{formatPercent(slice.share)}</span>
        </li>
      ))}
    </ul>
  );
}

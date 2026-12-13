import {
  formatChartNumber,
  formatPercent,
  getSeriesColor,
  type DonutSlice,
} from '../model/chart-adaptation';
import type { ChartSeries } from '../model/chart-spec';
import { ChartLegendButton } from '../chart-legend-button/ChartLegendButton';
import type { ChartVisibility } from './use-chart-visibility';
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

type Props = (DonutLegendProps | SeriesLegendProps) & { visibility: ChartVisibility };

export function ChartLegend(props: Props) {
  const { isVisible, toggle } = props.visibility;
  if (props.variant === 'series') {
    return (
      <ul className={styles.seriesList} aria-label="Легенда графика">
        {props.series.map((s, index) => (
          <li key={s.dataKey}>
            <ChartLegendButton
              className={styles.seriesItem}
              visible={isVisible(s.dataKey)}
              onToggle={() => toggle(s.dataKey)}
            >
              <span
                className={styles.swatch}
                style={{ backgroundColor: getSeriesColor(index) }}
                aria-hidden="true"
              />
              <span>{s.unit ? `${s.label} (${s.unit})` : s.label}</span>
            </ChartLegendButton>
          </li>
        ))}
      </ul>
    );
  }

  return (
    <ul className={styles.donutList} aria-label="Категории диаграммы">
      {props.slices.map((slice) => (
        <li key={slice.id}>
          <ChartLegendButton
            className={styles.donutItem}
            visible={isVisible(slice.id)}
            onToggle={() => toggle(slice.id)}
            title={slice.name}
          >
            <span
              className={styles.swatch}
              style={{ backgroundColor: slice.color }}
              aria-hidden="true"
            />
            <span className={styles.donutName}>{slice.name}</span>
            <span className={styles.donutValue}>
              {formatChartNumber(slice.value, props.unit)}
            </span>
            <span className={styles.donutShare}>
              {isVisible(slice.id) ? formatPercent(slice.share) : '—'}
            </span>
          </ChartLegendButton>
        </li>
      ))}
    </ul>
  );
}

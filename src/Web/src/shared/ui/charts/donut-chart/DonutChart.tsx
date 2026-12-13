import { Cell, Pie, PieChart, ResponsiveContainer, Tooltip } from 'recharts';
import { ChartLegend } from '../chart-legend/ChartLegend';
import type { ChartVisibility } from '../chart-legend/use-chart-visibility';
import { ChartTooltip } from '../chart-tooltip/ChartTooltip';
import { visibleDonutData, type DonutSlice } from '../model/chart-adaptation';
import type { ChartSeries, DonutSummary } from '../model/chart-spec';
import styles from './DonutChart.module.css';

type Props = {
  slices: readonly DonutSlice[];
  visibility: ChartVisibility;
  series: readonly ChartSeries[];
  donutSummary?: DonutSummary;
  solid?: boolean;
  prefersReducedMotion: boolean;
};

export function DonutChart({
  slices,
  visibility,
  series,
  donutSummary,
  solid = false,
  prefersReducedMotion,
}: Props) {
  const { visible, legend, total } = visibleDonutData(slices, visibility.isVisible);
  const plot = visible.length === 0 ? (
    <div className={styles.summary} role="status">Выберите категорию в легенде</div>
  ) : (
    <ResponsiveContainer width="100%" height="100%">
      <PieChart>
        <Tooltip content={<ChartTooltip series={series} isDonut donutTotal={total} />} />
        <Pie
          data={visible}
          dataKey="value"
          nameKey="name"
          cx="50%"
          cy="50%"
          innerRadius={solid ? 0 : donutSummary ? '67%' : '62%'}
          outerRadius={donutSummary ? '95%' : '88%'}
          paddingAngle={visible.length <= 1 ? 0 : 2}
          isAnimationActive={!donutSummary && !prefersReducedMotion}
          animationDuration={240}
          stroke={visible.length <= 1 ? 'none' : 'var(--chart-surface)'}
        >
          {visible.map((slice) => (
            <Cell key={slice.id} fill={slice.color} />
          ))}
        </Pie>
      </PieChart>
    </ResponsiveContainer>
  );

  if (donutSummary) {
    return (
      <div className={styles.summaryCanvas}>
        {plot}
        {!solid && <div className={styles.summary}>
          <strong>{donutSummary.value}</strong>
          <span>{donutSummary.caption}</span>
        </div>}
      </div>
    );
  }

  return (
    <div className={styles.layout}>
      <div className={styles.ringCanvas}>{plot}</div>
      <div className={styles.legendPane}>
        <ChartLegend variant="donut" slices={legend} unit={series[0]?.unit} visibility={visibility} />
      </div>
    </div>
  );
}

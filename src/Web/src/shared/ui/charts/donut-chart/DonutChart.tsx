import { Cell, Pie, PieChart, ResponsiveContainer, Tooltip } from 'recharts';
import { ChartLegend } from '../chart-legend/ChartLegend';
import { ChartTooltip } from '../chart-tooltip/ChartTooltip';
import type { DonutSlice } from '../model/chart-adaptation';
import type { ChartSeries, DonutSummary } from '../model/chart-spec';
import styles from './DonutChart.module.css';

type Props = {
  slices: readonly DonutSlice[];
  total: number;
  series: readonly ChartSeries[];
  donutSummary?: DonutSummary;
  prefersReducedMotion: boolean;
};

export function DonutChart({
  slices,
  total,
  series,
  donutSummary,
  prefersReducedMotion,
}: Props) {
  const pieData = [...slices];
  const paddingAngle = slices.length <= 1 ? 0 : 2;
  const isAnimationActive = !donutSummary && !prefersReducedMotion;
  const animationDuration = prefersReducedMotion ? 0 : 240;

  if (donutSummary) {
    return (
      <div className={styles.summaryCanvas}>
        <ResponsiveContainer width="100%" height="100%">
          <PieChart>
            <Tooltip
              content={<ChartTooltip series={series} isDonut donutTotal={total} />}
            />
            <Pie
              data={pieData}
              dataKey="value"
              nameKey="name"
              cx="50%"
              cy="50%"
              innerRadius="67%"
              outerRadius="95%"
              paddingAngle={paddingAngle}
              isAnimationActive={false}
              stroke={slices.length <= 1 ? 'none' : 'var(--chart-surface)'}
            >
              {slices.map((slice) => (
                <Cell key={slice.id} fill={slice.color} />
              ))}
            </Pie>
          </PieChart>
        </ResponsiveContainer>
        <div className={styles.summary}>
          <strong>{donutSummary.value}</strong>
          <span>{donutSummary.caption}</span>
        </div>
      </div>
    );
  }

  return (
    <div className={styles.layout}>
      <div className={styles.ringCanvas}>
        <ResponsiveContainer width="100%" height="100%">
          <PieChart>
            <Tooltip
              content={<ChartTooltip series={series} isDonut donutTotal={total} />}
            />
            <Pie
              data={pieData}
              dataKey="value"
              nameKey="name"
              cx="50%"
              cy="50%"
              innerRadius="62%"
              outerRadius="88%"
              paddingAngle={paddingAngle}
              isAnimationActive={isAnimationActive}
              animationDuration={animationDuration}
              stroke={slices.length <= 1 ? 'none' : 'var(--chart-surface)'}
            >
              {slices.map((slice) => (
                <Cell key={slice.id} fill={slice.color} />
              ))}
            </Pie>
          </PieChart>
        </ResponsiveContainer>
      </div>
      <div className={styles.legendPane}>
        <ChartLegend variant="donut" slices={slices} unit={series[0]?.unit} />
      </div>
    </div>
  );
}

import { memo } from 'react';
import { Area, AreaChart, Bar, BarChart, Cell, Line, LineChart, Pie, PieChart, YAxis } from 'recharts';
import { formatCell, type DashboardSource } from '@/entities/dashboard';
import styles from './SourcePreview.module.css';

function color(i: number) {
  return `var(--chart-series-0${i % 8 + 1})`;
}

function Chart({ source }: { source: DashboardSource }) {
  const spec = source.chartSpec;
  if (!spec) return null;
  const rows = source.rows ?? [];
  const props = { width: 108, height: 58, data: rows.slice(0, 40) };
  const series = spec.series.slice(0, 3).map(({ dataKey }, i) => ({
    dataKey, stroke: color(i), fill: color(i), isAnimationActive: false,
  }));

  if (spec.type === 'donut') {
    return <PieChart width={108} height={58}>
      <Pie data={rows} dataKey={spec.series[0]?.dataKey} innerRadius={15} outerRadius={24}
        isAnimationActive={false} stroke="var(--surface-card)">
        {rows.map((_, i) => <Cell key={i} fill={color(i)} />)}
      </Pie>
    </PieChart>;
  }
  if (spec.type === 'bar') {
    return <BarChart {...props}>{series.map(item => <Bar key={item.dataKey} {...item} maxBarSize={16} />)}</BarChart>;
  }
  if (spec.type === 'line') {
    return <LineChart {...props}><YAxis hide domain={['dataMin', 'dataMax']} />{series.map(item => (
      <Line key={item.dataKey} {...item} dot={rows.length < 2} strokeWidth={2} />
    ))}</LineChart>;
  }
  return <AreaChart {...props}>{series.map(item => <Area key={item.dataKey} {...item} fillOpacity={0.25} />)}</AreaChart>;
}

export const SourcePreview = memo(function SourcePreview({ source }: { source: DashboardSource }) {
  return <span className={styles.preview} aria-hidden="true" inert>
    {source.kind === 'chart' && <Chart source={source} />}
    {source.kind === 'text' && <span className={styles.text}>{source.text?.replace(/[*#_`]/g, '')}</span>}
    {source.kind === 'kpi' && <strong>{source.value} {source.unit}</strong>}
    {source.kind === 'table' && <span className={styles.rows}>
      {(source.rows ?? []).slice(0, 3).map((row, i) => (
        <span key={i}>{source.columns?.slice(0, 2).map(key => <span key={key}>{formatCell(row[key])}</span>)}</span>
      ))}
    </span>}
  </span>;
});

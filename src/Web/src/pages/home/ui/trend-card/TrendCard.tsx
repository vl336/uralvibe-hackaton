import { useRef, useState } from 'react';
import { Area, AreaChart, CartesianGrid, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts';
import { ChartExportMenu, ChartRenderer, type ChartSpec, type ChartView } from '@/shared/ui/charts';
import type { HeadcountDashboard } from '../../api/headcount';
import paper from '../../assets/dynamics-paper.png';
import { HomeSurface } from '../home-surface/HomeSurface';
import styles from './TrendCard.module.css';

const countFormat = new Intl.NumberFormat('ru-RU');
const monthFormat = new Intl.DateTimeFormat('ru-RU', { month: 'short', timeZone: 'UTC' });
const periodFormat = new Intl.DateTimeFormat('ru-RU', { month: 'short', year: 'numeric', timeZone: 'UTC' });
const changeFormat = new Intl.NumberFormat('ru-RU', {
  style: 'percent', signDisplay: 'exceptZero', maximumFractionDigits: 1,
});
const title = 'Динамика численности';
const chartViews: readonly ChartView[] = ['line', 'area', 'bar', 'horizontal-bar'];
const spec: ChartSpec = {
  version: 1, title, type: 'area', categoryKey: 'date',
  series: [{ dataKey: 'count', label: 'Численность', unit: 'чел.' }],
};

export function TrendCard({ dashboard }: { dashboard: HeadcountDashboard | null }) {
  const chartRef = useRef<HTMLDivElement>(null);
  const [chartView, setChartView] = useState<ChartView>('area');
  const months = dashboard?.months ?? [];
  const view = months.length > 1 ? chartView : 'area';
  const first = months[0];
  const latest = months.at(-1);
  const previousDate = latest ? new Date(latest.date.slice(0, 7) + '-01') : null;
  previousDate?.setUTCMonth(previousDate.getUTCMonth() - 3);
  const previousMonth = previousDate?.toISOString().slice(0, 7);
  const previous = months.find(({ date }) => date.slice(0, 7) === previousMonth);
  const change = latest && previous?.count ? (latest.count - previous.count) / previous.count : null;

  return (
    <HomeSurface id="trend-title" className={styles.card} paper={paper}>
      <header className={styles.header}>
        <h2 id="trend-title">{title}</h2>
        {first && latest && (
          <div className={styles.headerActions}>
            <p>{periodFormat.formatRange(new Date(first.date), new Date(latest.date))}</p>
            <ChartExportMenu
              target={chartRef}
              title={title}
              chartKind={view}
              chartViews={months.length > 1 ? chartViews : undefined}
              onChartViewChange={setChartView}
              hideValueAxis={view === 'area'}
              columns={['Дата', 'Численность, чел.']}
              rows={months.map(({ date, count }) => [date, count])}
            />
          </div>
        )}
      </header>
      {latest && (
        <>
          <div className={styles.metric}>
            <strong>{countFormat.format(latest.count)}</strong>
            {change !== null && <span>{changeFormat.format(change)} за 3 месяца</span>}
          </div>
          <div className={styles.plot} ref={chartRef} data-area={view === 'area'} role="img" aria-label={months.map(({ date, count }) =>
            `${periodFormat.format(new Date(date))} — ${countFormat.format(count)} чел.`).join(', ')}>
            {view === 'area' ? <ResponsiveContainer width="100%" height="100%">
              <AreaChart data={months} baseValue="dataMin" margin={{ top: 20, right: 18, bottom: 5, left: 46 }} accessibilityLayer={false}>
                <CartesianGrid vertical={false} stroke="var(--border-default)" />
                <XAxis
                  dataKey="date"
                  tickFormatter={(date: string) => monthFormat.format(new Date(date))}
                  height={24}
                  tickMargin={7}
                  tick={{ fill: 'var(--text-secondary)', fontSize: 12 }}
                  interval={0}
                  axisLine={false}
                  tickLine={false}
                  padding={{ left: 4, right: 4 }}
                />
                <YAxis domain={['auto', 'auto']} hide />
                <Tooltip
                  labelFormatter={(date) => periodFormat.format(new Date(String(date)))}
                  formatter={(value) => [countFormat.format(Number(value)), 'Численность']}
                />
                <Area
                  type="linear"
                  dataKey="count"
                  fill="var(--accent-primary)"
                  fillOpacity={0.10}
                  stroke="var(--accent-primary)"
                  strokeWidth={2.5}
                  dot={{ r: 4, fill: 'var(--surface-card)', strokeWidth: 2 }}
                  isAnimationActive={false}
                />
              </AreaChart>
            </ResponsiveContainer> : <ChartRenderer spec={spec} rows={months} chartView={view} hideTitle hideActions />}
          </div>
        </>
      )}
    </HomeSurface>
  );
}

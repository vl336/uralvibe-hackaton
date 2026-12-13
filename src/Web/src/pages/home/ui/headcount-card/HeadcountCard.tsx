import { useRef } from 'react';
import { Cell, Pie, PieChart, ResponsiveContainer } from 'recharts';
import { ChartExportMenu } from '@/shared/ui/charts';
import type { HeadcountDashboard } from '../../api/headcount';
import paper from '../../assets/headcount-paper.png';
import { HomeSurface } from '../home-surface/HomeSurface';
import styles from './HeadcountCard.module.css';

const colors = [
  'var(--accent-primary)',
  'var(--data-series-2)',
  'var(--data-series-3)',
  'var(--data-series-4)',
  'var(--data-series-5)',
  'var(--data-series-6)',
];
const countFormat = new Intl.NumberFormat('ru-RU');
const shareFormat = new Intl.NumberFormat('ru-RU', { style: 'percent', maximumFractionDigits: 1 });
const dateFormat = new Intl.DateTimeFormat('ru-RU', { dateStyle: 'medium', timeZone: 'UTC' });
const title = 'Структура персонала';

export function HeadcountCard({ dashboard }: { dashboard: HeadcountDashboard | null }) {
  const chartRef = useRef<HTMLDivElement>(null);
  const divisions = dashboard?.divisions ?? [];
  const total = divisions.reduce((sum, division) => sum + division.count, 0);
  const visible = divisions.length <= colors.length ? divisions : [
    ...divisions.slice(0, colors.length - 1),
    {
      name: 'Остальные дивизионы',
      count: divisions.slice(colors.length - 1).reduce((sum, division) => sum + division.count, 0),
    },
  ];
  return (
    <HomeSurface id="headcount-title" className={styles.card} paper={paper}>
      <header className={styles.header}>
        <h2 id="headcount-title">{title}</h2>
        {dashboard && (
          <div className={styles.headerActions}>
            <p>На {dateFormat.format(new Date(dashboard.reportDate))}</p>
            {total > 0 && (
              <ChartExportMenu
                target={chartRef}
                title={title}
                chartKind="donut"
                colors={colors}
                columns={['Дивизион', 'Численность, чел.', 'Доля, %']}
                rows={visible.map(({ name, count }) => [name, count, 100 * count / total])}
              />
            )}
          </div>
        )}
      </header>
      {dashboard && total > 0 && (
        <div className={styles.body} ref={chartRef}>
          <div className={styles.figure}>
            <div className={styles.plot} aria-hidden="true">
              <ResponsiveContainer width="100%" height="100%">
                <PieChart margin={{ top: 0, right: 0, bottom: 0, left: 0 }} accessibilityLayer={false}>
                  <Pie
                    data={visible}
                    dataKey="count"
                    nameKey="name"
                    startAngle={90}
                    endAngle={-270}
                    outerRadius="98%"
                    innerRadius="60%"
                    stroke="var(--surface-card)"
                    strokeWidth={1.5}
                    isAnimationActive={false}
                  >
                    {visible.map(({ name }, index) => <Cell key={name} fill={colors[index]} />)}
                  </Pie>
                </PieChart>
              </ResponsiveContainer>
            </div>
            <div className={styles.metric}><strong>{countFormat.format(total)}</strong><span>чел.</span></div>
          </div>
          <ul className={styles.legend}>
            {visible.map(({ name, count }, index) => (
              <li key={name}>
                <span className={styles.dot} style={{ backgroundColor: colors[index] }} aria-hidden="true" />
                <span>{name}</span>
                <span>{shareFormat.format(count / total)}</span>
              </li>
            ))}
          </ul>
        </div>
      )}
    </HomeSurface>
  );
}

import { useRef, useState } from 'react';
import { Cell, Pie, PieChart, ResponsiveContainer } from 'recharts';
import { ChartExportMenu, ChartLegendButton, ChartRenderer, useChartVisibility, type ChartSpec, type ChartView } from '@/shared/ui/charts';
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
const chartViews: readonly ChartView[] = ['donut', 'pie', 'bar', 'horizontal-bar'];
const barSpec: ChartSpec = {
  version: 1, title, type: 'bar', categoryKey: 'name',
  series: [{ dataKey: 'count', label: 'Численность', unit: 'чел.' }],
};

export function HeadcountCard({ dashboard }: { dashboard: HeadcountDashboard | null }) {
  const chartRef = useRef<HTMLDivElement>(null);
  const [view, setChartView] = useState<ChartView>('donut');
  const { isVisible, toggle } = useChartVisibility();
  const divisions = dashboard?.divisions ?? [];
  const groups = divisions.length <= colors.length ? divisions : [
    ...divisions.slice(0, colors.length - 1),
    {
      name: 'Остальные дивизионы',
      count: divisions.slice(colors.length - 1).reduce((sum, division) => sum + division.count, 0),
    },
  ];
  const legend = groups.map(({ name, count }, index) => ({
    name, count, color: colors[index], visible: isVisible(name),
  }));
  const slices = legend.filter((item) => item.visible);
  const total = slices.reduce((sum, item) => sum + item.count, 0);
  const hasData = legend.some((item) => item.count > 0);
  const radial = view === 'donut' || view === 'pie';
  const categoryColors = new Map(legend.map(({ name, color }) => [name, color]));

  return (
    <HomeSurface id="headcount-title" className={styles.card} paper={paper}>
      <header className={styles.header}>
        <h2 id="headcount-title">{title}</h2>
        {dashboard && (
          <div className={styles.headerActions}>
            <p>На {dateFormat.format(new Date(dashboard.reportDate))}</p>
            {hasData && (
              <ChartExportMenu
                target={chartRef}
                title={title}
                chartKind={view}
                chartViews={chartViews}
                onChartViewChange={setChartView}
                colorByCategory={!radial}
                colors={slices.map(({ color }) => color)}
                columns={radial ? ['Дивизион', 'Численность, чел.', 'Доля, %'] : ['Дивизион', 'Численность, чел.']}
                rows={total > 0 ? slices.map(({ name, count }) => radial ? [name, count, 100 * count / total] : [name, count]) : []}
              />
            )}
          </div>
        )}
      </header>
      {hasData && (
        <div className={styles.body} ref={chartRef} data-radial={radial}>
          {radial ? (
            <div className={styles.figure}>
              <div className={styles.plot} aria-hidden="true">
                <ResponsiveContainer width="100%" height="100%">
                  <PieChart margin={{ top: 0, right: 0, bottom: 0, left: 0 }} accessibilityLayer={false}>
                    <Pie
                      data={slices}
                      dataKey="count"
                      nameKey="name"
                      startAngle={90}
                      endAngle={-270}
                      outerRadius="98%"
                      innerRadius={view === 'donut' ? '60%' : 0}
                      stroke="var(--surface-card)"
                      strokeWidth={1.5}
                      isAnimationActive={false}
                    >
                      {slices.map(({ name, color }) => <Cell key={name} fill={color} />)}
                    </Pie>
                  </PieChart>
                </ResponsiveContainer>
              </div>
              {(view === 'donut' || total === 0) && (
                <div className={styles.metric} role="status">
                  {total > 0 ? (
                    <><strong>{countFormat.format(total)}</strong><span>чел.</span></>
                  ) : (
                    <span>Выберите дивизион в легенде</span>
                  )}
                </div>
              )}
            </div>
          ) : total > 0 ? (
            <ChartRenderer
              spec={barSpec}
              rows={slices}
              chartView={view}
              categoryColors={categoryColors}
              hideTitle
              hideActions
            />
          ) : (
            <p className={styles.hint} role="status">Выберите дивизион в легенде</p>
          )}
          <ul className={styles.legend} aria-label="Дивизионы">
            {legend.map(({ name, count, color, visible }) => (
              <li key={name}>
                <ChartLegendButton className={styles.legendItem} visible={visible} onToggle={() => toggle(name)}>
                  <span className={styles.dot} style={{ backgroundColor: color }} aria-hidden="true" />
                  <span>{name}</span>
                  <span>{visible && total > 0 ? shareFormat.format(count / total) : '—'}</span>
                </ChartLegendButton>
              </li>
            ))}
          </ul>
        </div>
      )}
    </HomeSurface>
  );
}

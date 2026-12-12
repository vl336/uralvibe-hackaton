import { Area, AreaChart, CartesianGrid, ResponsiveContainer, XAxis, YAxis } from 'recharts';
import paper from '../../assets/dynamics-paper.png';
import { HomeSurface } from '../home-surface/HomeSurface';
import styles from './TrendCard.module.css';

const headcountByMonth = [
  { month: 'Июл', count: 1084 },
  { month: 'Авг', count: 1119 },
  { month: 'Сен', count: 1177 },
  { month: 'Окт', count: 1183 },
  { month: 'Ноя', count: 1239 },
  { month: 'Дек', count: 1284 },
];

export function TrendCard() {
  return (
    <HomeSurface id="trend-title" className={styles.card} paper={paper}>
      <header className={styles.header}>
        <h2 id="trend-title">Динамика численности</h2>
        <p>Пример за 6 месяцев</p>
      </header>
      <div className={styles.metric}><strong>1 284</strong><span>+5,2% к прошлому кварталу</span></div>
      <div className={styles.plot} role="img" aria-label="Пример роста численности с июля по декабрь, с 1 084 до 1 284 сотрудников">
        <ResponsiveContainer width="100%" height="100%">
          <AreaChart data={headcountByMonth} baseValue={1080} margin={{ top: 20, right: 18, bottom: 5, left: 46 }} accessibilityLayer={false}>
            <CartesianGrid vertical={false} stroke="var(--border-default)" />
            <XAxis
              dataKey="month"
              height={24}
              tickMargin={7}
              tick={{ fill: 'var(--text-secondary)', fontSize: 12 }}
              interval={0}
              axisLine={false}
              tickLine={false}
              padding={{ left: 4, right: 4 }}
            />
            <YAxis domain={[1080, 1290]} ticks={[1080, 1150, 1220, 1290]} hide />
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
        </ResponsiveContainer>
      </div>
    </HomeSurface>
  );
}

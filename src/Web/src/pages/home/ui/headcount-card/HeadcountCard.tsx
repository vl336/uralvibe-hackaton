import { Cell, Pie, PieChart, ResponsiveContainer } from 'recharts';
import paper from '../../assets/headcount-paper.png';
import { HomeSurface } from '../home-surface/HomeSurface';
import styles from './HeadcountCard.module.css';

const departments = [
  { name: 'Продукт', percent: 28, color: 'var(--accent-primary)' },
  { name: 'Разработка', percent: 24, color: 'var(--data-series-2)' },
  { name: 'Маркетинг', percent: 14, color: 'var(--data-series-3)' },
  { name: 'Операции', percent: 12, color: 'var(--data-series-4)' },
  { name: 'Продажи', percent: 11, color: 'var(--data-series-5)' },
  { name: 'Прочие', percent: 11, color: 'var(--data-series-6)' },
];

export function HeadcountCard() {
  return (
    <HomeSurface id="headcount-title" className={styles.card} paper={paper}>
      <header className={styles.header}>
        <h2 id="headcount-title">Структура персонала</h2>
        <p>Пример за месяц</p>
      </header>
      <div className={styles.body}>
        <div className={styles.figure}>
          <div className={styles.plot} aria-hidden="true">
            <ResponsiveContainer width="100%" height="100%">
              <PieChart margin={{ top: 0, right: 0, bottom: 0, left: 0 }} accessibilityLayer={false}>
                <Pie
                  data={departments}
                  dataKey="percent"
                  nameKey="name"
                  startAngle={90}
                  endAngle={-270}
                  outerRadius="98%"
                  innerRadius="60%"
                  stroke="var(--surface-card)"
                  strokeWidth={1.5}
                  isAnimationActive={false}
                >
                  {departments.map(({ name, color }) => <Cell key={name} fill={color} />)}
                </Pie>
              </PieChart>
            </ResponsiveContainer>
          </div>
          <div className={styles.metric}><strong>1 284</strong><span>сотрудника</span></div>
        </div>
        <ul className={styles.legend}>
          {departments.map(({ name, percent, color }) => (
            <li key={name}>
              <span className={styles.dot} style={{ backgroundColor: color }} aria-hidden="true" />
              <span>{name}</span>
              <span>{percent}%</span>
            </li>
          ))}
        </ul>
      </div>
    </HomeSurface>
  );
}

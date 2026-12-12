import { useState } from 'react';
import { ChartRenderer, type ChartRow, type ChartSpec } from '@/shared/ui/charts';
import styles from './ChartsPreview.module.css';

const roles42Rows: ChartRow[] = Array.from({ length: 42 }, (_, i) => ({
  role: `Должность с длинным названием №${i + 1}`,
  headcount: Math.max(1, Math.round(140 / (i + 1.2))),
}));

const roles42DonutSpec: ChartSpec = {
  version: 1,
  type: 'donut',
  title: 'Численность по должностям (42 категории)',
  subtitle: 'Действующие сотрудники, чел.',
  categoryKey: 'role',
  series: [{ dataKey: 'headcount', label: 'Численность', unit: 'чел.' }],
};

const dept9Rows: ChartRow[] = [
  { dept: 'Разработка', headcount: 210 },
  { dept: 'Продажи', headcount: 145 },
  { dept: 'Поддержка', headcount: 98 },
  { dept: 'Маркетинг', headcount: 64 },
  { dept: 'Аналитика', headcount: 52 },
  { dept: 'HR', headcount: 34 },
  { dept: 'Финансы', headcount: 25 },
  { dept: 'Юридический отдел', headcount: 14 },
  { dept: 'АХО', headcount: 9 },
];

const dept9DonutSpec: ChartSpec = {
  version: 1,
  type: 'donut',
  title: 'Структура подразделений (9 категорий → топ-6 + Прочее)',
  subtitle: 'Доли от общей численности',
  categoryKey: 'dept',
  series: [{ dataKey: 'headcount', label: 'Сотрудники', unit: 'чел.' }],
};

const line32Rows: ChartRow[] = Array.from({ length: 32 }, (_, i) => {
  const day = String((i % 28) + 1).padStart(2, '0');
  const month = i < 28 ? '01' : '02';
  return {
    date: `2025-${month}-${day}`,
    headcount: 5990 + Math.round(Math.sin(i * 0.45) * 160 + i * 5.5),
  };
});

const line32Spec: ChartSpec = {
  version: 1,
  type: 'line',
  title: 'Динамика численности (32 точки, узкий диапазон 5 990..6 354)',
  subtitle: 'Ежедневный срез',
  categoryKey: 'date',
  series: [{ dataKey: 'headcount', label: 'Численность', unit: 'чел.' }],
};

const mixedBarRows: ChartRow[] = [
  { dept: 'Разработка', delta: 42 },
  { dept: 'Продажи', delta: -18 },
  { dept: 'Поддержка', delta: 15 },
  { dept: 'Маркетинг', delta: -27 },
  { dept: null, delta: 9 },
  { dept: null, delta: -6 },
];

const mixedBarSpec: ChartSpec = {
  version: 1,
  type: 'bar',
  orientation: 'vertical',
  title: 'Прирост / отток по отделам (смешанные + дубли null)',
  subtitle: 'Изменение за квартал',
  categoryKey: 'dept',
  series: [{ dataKey: 'delta', label: 'Дельта', unit: 'чел.' }],
};

const areaGapsRows: ChartRow[] = [
  { month: '2025-01', plan: 1200000, fact: 1150000 },
  { month: '2025-02', plan: 1350000, fact: null },
  { month: '2025-03', plan: 1500000, fact: 1480000 },
  { month: '2025-04', plan: 1620000, fact: 1710000 },
];

const areaGapsSpec: ChartSpec = {
  version: 1,
  type: 'area',
  title: 'Фонд оплаты (крупные числа и пропуск null)',
  subtitle: 'План и факт, ₽',
  categoryKey: 'month',
  series: [
    { dataKey: 'plan', label: 'План', unit: '₽' },
    { dataKey: 'fact', label: 'Факт', unit: '₽' },
  ],
};

const emptyNumericSpec: ChartSpec = {
  version: 1,
  type: 'bar',
  title: 'Плохой запрос (все значения null)',
  categoryKey: 'name',
  series: [{ dataKey: 'val', label: 'Значение' }],
};

const emptyNumericRows: ChartRow[] = [
  { name: 'А', val: null },
  { name: 'Б', val: 'нет данных' },
];

const qualitySpec: ChartSpec = {
  version: 1,
  type: 'donut',
  title: 'Качество ответов (0% верно)',
  categoryKey: 'label',
  series: [{ dataKey: 'count', label: 'Ответы' }],
};

const qualityZeroRows: ChartRow[] = [
  { label: 'Верно', count: 0 },
  { label: 'С ошибкой', count: 5 },
];

export default function ChartsPreview() {
  const [theme, setTheme] = useState<'paper' | 'white'>('paper');

  return (
    <main className={styles.page} data-theme={theme}>
      <header className={styles.toolbar}>
        <h1>Проверка диаграмм Metron (Issue #39)</h1>
        <div className={styles.themeButtons}>
          <button type="button" onClick={() => setTheme('paper')} data-active={theme === 'paper'}>
            Paper
          </button>
          <button type="button" onClick={() => setTheme('white')} data-active={theme === 'white'}>
            White
          </button>
        </div>
      </header>

      <section className={styles.section}>
        <h2>Узкая колонка `/workspace` (380 px с отступами)</h2>
        <div className={styles.narrowGrid}>
          <article className={styles.card}>
            <ChartRenderer spec={roles42DonutSpec} rows={roles42Rows} />
          </article>
          <article className={styles.card}>
            <ChartRenderer spec={line32Spec} rows={line32Rows} />
          </article>
          <article className={styles.card}>
            <ChartRenderer spec={dept9DonutSpec} rows={dept9Rows} />
          </article>
        </div>
      </section>

      <section className={styles.section}>
        <h2>Широкая область и сложные / плохие запросы</h2>
        <div className={styles.wideGrid}>
          <article className={styles.card}>
            <ChartRenderer spec={dept9DonutSpec} rows={dept9Rows} />
          </article>
          <article className={styles.card}>
            <ChartRenderer spec={mixedBarSpec} rows={mixedBarRows} />
          </article>
          <article className={styles.card}>
            <ChartRenderer spec={areaGapsSpec} rows={areaGapsRows} />
          </article>
          <article className={styles.card}>
            <ChartRenderer spec={emptyNumericSpec} rows={emptyNumericRows} />
          </article>
          <article className={styles.card}>
            <ChartRenderer
              spec={qualitySpec}
              rows={qualityZeroRows}
              donutSummary={{
                value: '0%',
                caption: 'верно',
                colors: ['var(--chart-positive)', 'var(--chart-negative)'],
              }}
            />
          </article>
        </div>
      </section>
    </main>
  );
}

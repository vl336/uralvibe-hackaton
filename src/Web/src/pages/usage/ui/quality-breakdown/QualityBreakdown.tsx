import { ChartRenderer, type ChartSpec } from '@/shared/ui/charts';
import type { UsageDashboard } from '../../api/dashboard';
import { formatCount, formatRatio } from '../../lib/format';
import styles from './QualityBreakdown.module.css';

const qualitySpec: ChartSpec = {
  version: 1,
  type: 'donut',
  title: 'Качество ответов',
  categoryKey: 'label',
  series: [{ dataKey: 'count', label: 'Ответы' }],
};

export function QualityBreakdown({ quality }: { quality: UsageDashboard['quality'] }) {
  const rows = [
    { label: 'Верно', count: quality.correct },
    { label: 'С ошибкой', count: quality.incorrect },
  ];
  return (
    <section className={styles.panel} aria-labelledby="usage-quality">
      <h2 id="usage-quality">{qualitySpec.title}</h2>
      <p>Доля корректных среди проверенных ответов</p>
      {quality.evaluated > 0 ? (
        <>
          <ChartRenderer
            spec={qualitySpec}
            rows={rows}
            hideTitle
            donutSummary={{
              value: formatRatio(quality.accuracy),
              caption: 'верно',
              colors: ['var(--chart-positive)', 'var(--chart-negative)'],
            }}
          />
          <dl className={styles.legend}>
            {rows.map(({ label, count }) => (
              <div key={label}>
                <dt>{label}</dt>
                <dd>{formatCount(count)}</dd>
              </div>
            ))}
          </dl>
        </>
      ) : (
        <p className={styles.empty}>
          {quality.eligible ? 'Пока нет оценок. Доля появится после проверки.' : 'Пока нет ответов для проверки.'}
        </p>
      )}
      <footer>
        Проверено {formatCount(quality.evaluated)} из {formatCount(quality.eligible)}
        {quality.coverage != null && ` · ${formatRatio(quality.coverage)}`}
      </footer>
    </section>
  );
}

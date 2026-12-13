import { ChartLegendButton, ChartRenderer, useChartVisibility, type ChartSpec } from '@/shared/ui/charts';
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
const categoryColors = new Map([['Верно', 'var(--chart-positive)'], ['С ошибкой', 'var(--chart-negative)']]);

export function QualityBreakdown({ quality }: { quality: UsageDashboard['quality'] }) {
  const { isVisible, toggle } = useChartVisibility();
  const rows = [
    { label: 'Верно', count: quality.correct },
    { label: 'С ошибкой', count: quality.incorrect },
  ];
  const selected = rows.filter(({ label }) => isVisible(label));
  const single = selected.length === 1 ? selected[0] : null;

  return (
    <section className={styles.panel} aria-labelledby="usage-quality">
      <h2 id="usage-quality">{qualitySpec.title}</h2>
      <p>{single ? 'Число ответов в выбранной категории' : 'Доля корректных среди проверенных ответов'}</p>
      {quality.evaluated > 0 ? (
        <>
          {selected.some(({ count }) => count > 0) ? (
            <ChartRenderer
              spec={qualitySpec}
              rows={selected}
              categoryColors={categoryColors}
              hideTitle
              donutSummary={{
                value: single ? formatCount(single.count) : formatRatio(quality.accuracy),
                caption: single ? single.label : 'верно',
                colors: ['var(--chart-positive)', 'var(--chart-negative)'],
              }}
            />
          ) : (
            <div className={styles.hint} role="status">
              {single ? 'В этой категории пока нет ответов' : 'Выберите категорию в легенде'}
            </div>
          )}
          <ul className={styles.legend} aria-label="Категории ответов">
            {rows.map(({ label, count }) => (
              <li key={label}>
                <ChartLegendButton className={styles.legendItem} visible={isVisible(label)} onToggle={() => toggle(label)}>
                  <span>{label}</span>
                  <strong>{formatCount(count)}</strong>
                </ChartLegendButton>
              </li>
            ))}
          </ul>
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

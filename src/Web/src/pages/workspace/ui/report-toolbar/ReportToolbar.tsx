import { Button } from '@/shared/ui/button/Button';
import { SegmentedControl } from '@/shared/ui/segmented-control/SegmentedControl';
import chevron from '../../assets/chevron-left.svg';
import type { ReportView } from '../../model/use-workspace';
import styles from './ReportToolbar.module.css';

type Props = {
  parametersOpen: boolean;
  chartCount: number;
  view: ReportView;
  canRefresh: boolean;
  isRefreshing: boolean;
  onToggleParameters: () => void;
  onView: (view: ReportView) => void;
  onRefresh: () => void;
};

export function ReportToolbar({
  parametersOpen,
  chartCount,
  view,
  canRefresh,
  isRefreshing,
  onToggleParameters,
  onView,
  onRefresh,
}: Props) {
  const reportViews = [
    { value: 'table', label: 'Таблица' },
    { value: 'chart', label: chartCount > 1 ? 'Графики' : 'График' },
    { value: 'text', label: 'Текст' },
    { value: 'sql', label: 'SQL' },
  ] as const;

  return (
    <div className={styles.toolbar} data-expanded={parametersOpen}>
      <Button
        size="compact"
        variant="secondary"
        className={styles.parameters}
        aria-expanded={parametersOpen}
        aria-controls="report-parameters"
        onClick={onToggleParameters}
      >
        <img alt="" src={chevron} />Параметры
      </Button>
      <SegmentedControl className={styles.views} label="Вид результата" options={reportViews} value={view} onChange={onView} />
      <div className={styles.actions}>
        <Button size="compact" className={styles.refresh} onClick={onRefresh} disabled={!canRefresh || isRefreshing}>
          {isRefreshing ? 'Обновление…' : 'Обновить'}
        </Button>
        {view === 'table' && (
          <div className={styles.pagination} aria-label="Страницы результата">
            <Button className={styles.arrow} size="compact" variant="secondary" aria-label="Предыдущая страница" disabled>
              <img alt="" src={chevron} />
            </Button>
            <input aria-label="Текущая страница" value="1" readOnly inputMode="numeric" />
            <span aria-label="из одной страницы">/ 1</span>
            <Button className={`${styles.arrow} ${styles.next}`} size="compact" variant="secondary" aria-label="Следующая страница" disabled>
              <img alt="" src={chevron} />
            </Button>
          </div>
        )}
      </div>
    </div>
  );
}

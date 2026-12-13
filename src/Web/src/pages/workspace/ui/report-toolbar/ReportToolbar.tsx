import { Button } from '@/shared/ui/button/Button';
import { SegmentedControl } from '@/shared/ui/segmented-control/SegmentedControl';
import chevron from '../../assets/chevron-left.svg';
import type { WorkspaceTab } from '../workspace-page/use-workspace-tabs';
import styles from './ReportToolbar.module.css';

type Props = {
  hasResult: boolean;
  parametersOpen: boolean;
  chartCount: number;
  view: WorkspaceTab;
  canRefresh: boolean;
  isRefreshing: boolean;
  onToggleParameters: () => void;
  onView: (view: WorkspaceTab) => void;
  onRefresh: () => void;
};

export function ReportToolbar({
  hasResult,
  parametersOpen,
  chartCount,
  view,
  canRefresh,
  isRefreshing,
  onToggleParameters,
  onView,
  onRefresh,
}: Props) {
  const dashboard = view === 'dashboards';
  const reportViews = [
    { value: 'table', label: 'Таблица' },
    { value: 'chart', label: chartCount > 1 ? 'Графики' : 'График' },
    { value: 'text', label: 'Текст' },
    { value: 'sql', label: 'SQL' },
    { value: 'dashboards', label: 'Дашборды' },
  ] as const;

  return (
    <div className={styles.toolbar}>
      <SegmentedControl className={styles.views} label="Вид результата" options={reportViews} value={view} onChange={onView} />
      {!dashboard && <div className={styles.actions}>
        <Button
          size="compact"
          variant="secondary"
          className={styles.parameters}
          disabled={!hasResult}
          aria-expanded={parametersOpen}
          aria-controls="report-parameters"
          onClick={onToggleParameters}
        >
          <img alt="" src={chevron} />Параметры
        </Button>
        <Button size="compact" onClick={onRefresh} disabled={!canRefresh || isRefreshing}>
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
      </div>}
    </div>
  );
}

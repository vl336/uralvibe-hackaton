import type { ExportFormat } from '@/features/export-result';
import { ActionMenu } from '@/shared/ui/action-menu/ActionMenu';
import { Button } from '@/shared/ui/button/Button';
import { SegmentedControl } from '@/shared/ui/segmented-control/SegmentedControl';
import chevronDown from '../../assets/chevron-down.svg';
import chevron from '../../assets/chevron-left.svg';
import share from '../../assets/share.svg';
import type { ReportView } from '../../model/use-workspace';
import { reportViews } from '../report-result/ReportResult';
import styles from './ReportToolbar.module.css';

type Props = {
  parametersOpen: boolean;
  view: ReportView;
  canRefresh: boolean;
  isRefreshing: boolean;
  canSave: boolean;
  saved: boolean;
  isSaving: boolean;
  isUpdatingFavorite: boolean;
  onToggleParameters: () => void;
  onView: (view: ReportView) => void;
  onRefresh: () => void;
  onSave: () => void;
  onShare: () => void;
  onExport: (format: ExportFormat) => Promise<void>;
};

export function ReportToolbar({
  parametersOpen,
  view,
  canRefresh,
  isRefreshing,
  canSave,
  saved,
  isSaving,
  isUpdatingFavorite,
  onToggleParameters,
  onView,
  onRefresh,
  onSave,
  onShare,
  onExport,
}: Props) {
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
        <div className={styles.reportActions}>
          <Button size="compact" className={styles.refresh} onClick={onRefresh} disabled={!canRefresh || isRefreshing}>
            {isRefreshing ? 'Обновление…' : 'Обновить'}
          </Button>
          {canSave && (
            <Button
              variant="secondary"
              size="compact"
              className={styles.save}
              onClick={onSave}
              disabled={isSaving || isUpdatingFavorite}
            >
              {isSaving ? 'Сохранение…' : saved ? 'Сохранить изменения' : 'Сохранить отчёт'}
            </Button>
          )}
          <Button variant="secondary" size="compact" className={styles.share} aria-label="Поделиться отчётом" onClick={onShare}>
            <img alt="" src={share} />
          </Button>
          <ActionMenu
            label="Экспорт результата"
            triggerContent={<>Экспорт <img alt="" src={chevronDown} /></>}
            items={[
              { id: 'xlsx', label: 'Excel', onSelect: () => void onExport('xlsx') },
              { id: 'csv', label: 'CSV', onSelect: () => void onExport('csv') },
              { id: 'sql', label: 'SQL', onSelect: () => void onExport('sql') },
            ]}
          />
        </div>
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

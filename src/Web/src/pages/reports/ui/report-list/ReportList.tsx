import type { ReportSummary } from '@/entities/report';
import { Button } from '@/shared/ui/button/Button';
import ownedPaper from '../../assets/owned-paper.png';
import sharedPaper from '../../assets/shared-paper.png';
import type { ReportScope } from '../../model/report-history';
import { ReportRow } from '../report-row/ReportRow';
import styles from './ReportList.module.css';

type Props = {
  scope: ReportScope;
  reports: readonly ReportSummary[];
  filtered: boolean;
  pendingIds: ReadonlySet<string>;
  isLoading: boolean;
  error: string | null;
  onRetry: () => void;
  onToggleFavorite: (report: ReportSummary) => void;
  onDelete: (report: ReportSummary) => void;
  onOpen: (report: ReportSummary) => void;
};

export function ReportList({
  scope,
  reports,
  filtered,
  pendingIds,
  isLoading,
  error,
  onRetry,
  onToggleFavorite,
  onOpen,
  onDelete,
}: Props) {
  return (
    <div className={styles.surface} aria-busy={isLoading}>
      <img className={styles.paper} src={scope === 'owned' ? ownedPaper : sharedPaper} alt="" />
      {error ? (
        <div className={styles.empty} role="alert">
          <p>{error}</p>
          <Button size="compact" variant="secondary" onClick={onRetry}>
            Повторить
          </Button>
        </div>
      ) : isLoading && reports.length === 0 ? (
        <p className={styles.empty}>Загрузка отчётов…</p>
      ) : reports.length ? (
        <div className={styles.scroll} role="region" aria-label="Список отчётов">
          <table className={styles.table}>
            <colgroup><col /><col /><col /><col /><col /></colgroup>
            <thead>
              <tr>
                <th scope="col">Название</th>
                <th scope="col">Автор</th>
                <th scope="col">Изменён</th>
                <th scope="col">Доступ</th>
                <th scope="col" aria-label="Действия" />
              </tr>
            </thead>
            <tbody>
              {reports.map((report) => (
                <ReportRow
                  key={report.id}
                  report={report}
                  pending={isLoading || pendingIds.has(report.id)}
                  onToggleFavorite={() => onToggleFavorite(report)}
                  onDelete={() => onDelete(report)}
                  onOpen={() => onOpen(report)}
                />
              ))}
            </tbody>
          </table>
        </div>
      ) : scope === 'favorites' && !filtered ? (
        <p className={styles.empty}>В избранном пока нет отчётов. Нажмите на звезду рядом с названием отчёта, чтобы добавить его сюда.</p>
      ) : <p className={styles.empty}>По заданным условиям отчёты не найдены.</p>}
    </div>
  );
}

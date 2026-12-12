import ownedPaper from '../../assets/owned-paper.png';
import sharedPaper from '../../assets/shared-paper.png';
import type { ReportScope, ReportSummary } from '../../model/report-history';
import { ReportRow } from '../report-row/ReportRow';
import styles from './ReportList.module.css';

type Props = {
  scope: ReportScope;
  reports: readonly ReportSummary[];
  favorites: ReadonlySet<string>;
  onToggleFavorite: (id: string) => void;
  onOpen: (report: ReportSummary) => void;
};

export function ReportList({ scope, reports, favorites, onToggleFavorite, onOpen }: Props) {
  return (
    <div className={styles.surface}>
      <img className={styles.paper} src={scope === 'owned' ? ownedPaper : sharedPaper} alt="" />
      {reports.length ? (
        <div className={styles.scroll} role="region" aria-label="Список отчётов" tabIndex={0}>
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
                  favorite={favorites.has(report.id)}
                  onToggleFavorite={() => onToggleFavorite(report.id)}
                  onOpen={() => onOpen(report)}
                />
              ))}
            </tbody>
          </table>
        </div>
      ) : <p className={styles.empty}>По заданным условиям отчёты не найдены.</p>}
    </div>
  );
}

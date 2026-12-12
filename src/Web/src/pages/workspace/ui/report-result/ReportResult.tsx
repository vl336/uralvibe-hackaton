import { Button } from '@/shared/ui/button/Button';
import { formatCount, reportSql, reportSummary, type ColumnId, type Department } from '../../model/demo-report';
import { ResultTable } from '../result-table/ResultTable';
import styles from './ReportResult.module.css';

export const reportViews = [
  { value: 'table', label: 'Таблица' },
  { value: 'chart', label: 'График' },
  { value: 'text', label: 'Текст' },
  { value: 'sql', label: 'SQL' },
] as const;

export type ReportView = (typeof reportViews)[number]['value'];

type Props = {
  view: ReportView;
  rows: readonly Department[];
  visibleColumns: readonly ColumnId[];
  onCopySql: () => void;
};

export function ReportResult({ view, rows, visibleColumns, onCopySql }: Props) {
  const maximum = Math.max(1, ...rows.map(({ headcount }) => headcount));

  return (
    <section className={styles.result} aria-label="Результат отчёта">
      {view === 'table' && <ResultTable rows={rows} visibleColumns={visibleColumns} />}
      {view === 'chart' && (
        <div className={styles.inner}>
          <h2>Сотрудники по подразделениям</h2>
          <ul className={styles.chart} aria-label="Численность сотрудников">
            {rows.map(({ name, headcount }) => (
              <li key={name}>
                <span>{name}</span>
                <div className={styles.track} aria-hidden="true">
                  <div className={styles.bar} style={{ inlineSize: `${headcount / maximum * 100}%` }} />
                </div>
                <strong>{formatCount(headcount)}</strong>
              </li>
            ))}
          </ul>
        </div>
      )}
      {view === 'text' && (
        <div className={styles.inner}>
          <h2>Вывод Metron</h2>
          <p>{reportSummary}</p>
        </div>
      )}
      {view === 'sql' && (
        <div className={styles.inner}>
          <header className={styles.sqlHeader}>
            <h2>SQL-запрос</h2>
            <Button size="compact" variant="secondary" onClick={onCopySql}>Копировать SQL</Button>
          </header>
          <pre tabIndex={0}><code>{reportSql}</code></pre>
        </div>
      )}
    </section>
  );
}

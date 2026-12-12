import { Button } from '@/shared/ui/button/Button';
import { ChartRenderer, type ChartRow, type ChartSpec } from '@/shared/ui/charts';
import { MarkdownText } from '@/shared/ui/markdown-text/MarkdownText';
import type { ReportView } from '../../model/use-workspace';
import { ResultTable } from '../result-table/ResultTable';
import styles from './ReportResult.module.css';

export const reportViews = [
  { value: 'table', label: 'Таблица' },
  { value: 'chart', label: 'График' },
  { value: 'text', label: 'Текст' },
  { value: 'sql', label: 'SQL' },
] as const;

type Props = {
  view: ReportView;
  rows: readonly ChartRow[];
  totalRowsCount: number;
  visibleColumns: readonly string[];
  chartSpec: ChartSpec | null;
  answerText: string;
  executedSql: string;
  truncated?: boolean;
  onCopySql: () => void;
};

export function ReportResult({
  view,
  rows,
  totalRowsCount,
  visibleColumns,
  chartSpec,
  answerText,
  executedSql,
  truncated = false,
  onCopySql,
}: Props) {
  return (
    <section className={styles.result} aria-label="Результат отчёта">
      {view === 'table' && (
        <ResultTable
          rows={rows}
          totalRowsCount={totalRowsCount}
          visibleColumns={visibleColumns}
          truncated={truncated}
        />
      )}
      {view === 'chart' && (
        <div className={styles.inner}>
          {chartSpec ? (
            <ChartRenderer spec={chartSpec} rows={rows} />
          ) : (
            <p>Для этого ответа график не сформирован. Посмотрите вкладки «Таблица» или «Текст».</p>
          )}
        </div>
      )}
      {view === 'text' && (
        <div className={styles.inner}>
          <h2>Вывод Metron</h2>
          {answerText ? (
            <MarkdownText content={answerText} />
          ) : (
            <p>Текстовый вывод появится после выполнения запроса.</p>
          )}
        </div>
      )}
      {view === 'sql' && (
        <div className={styles.inner}>
          <header className={styles.sqlHeader}>
            <h2>SQL-запрос</h2>
            <Button size="compact" variant="secondary" onClick={onCopySql} disabled={!executedSql}>
              Копировать SQL
            </Button>
          </header>
          {executedSql ? (
            <pre tabIndex={0}>
              <code>{executedSql}</code>
            </pre>
          ) : (
            <p>SQL недоступен для этого ответа.</p>
          )}
        </div>
      )}
    </section>
  );
}

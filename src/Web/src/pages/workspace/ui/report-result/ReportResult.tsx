import type { AnalyticsChart } from '@/entities/analytics';
import { Button } from '@/shared/ui/button/Button';
import { ChartRenderer, type ChartRow, type ChartView } from '@/shared/ui/charts';
import { MarkdownText } from '@/shared/ui/markdown-text/MarkdownText';
import type { ChartLayout } from '../../model/chart-layout';
import { isGradeCategory } from '../../model/report-charts';
import type { ReportView } from '../../model/use-workspace';
import { ReportChartGrid } from '../report-chart-grid/ReportChartGrid';
import { ResultTable } from '../result-table/ResultTable';
import styles from './ReportResult.module.css';

type Props = {
  view: ReportView;
  rows: readonly ChartRow[];
  totalRowsCount: number;
  visibleColumns: readonly string[];
  charts: readonly AnalyticsChart[];
  chartViews: Readonly<Record<string, ChartView>>;
  onChartViewChange: (id: string, view: ChartView) => void;
  fullWidthChartIds: string[];
  onLayoutChange?: (layout: ChartLayout) => void;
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
  charts,
  chartViews,
  onChartViewChange,
  fullWidthChartIds,
  onLayoutChange,
  answerText,
  executedSql,
  truncated = false,
  onCopySql,
}: Props) {
  return (
    <section className={styles.result} data-grid={view === 'chart' && charts.length > 1} aria-label="Результат отчёта">
      {view === 'table' && (
        <ResultTable
          rows={rows}
          totalRowsCount={totalRowsCount}
          visibleColumns={visibleColumns}
          truncated={truncated}
        />
      )}
      {view === 'chart' && charts.length > 1 && (
        <ReportChartGrid
          charts={charts}
          chartViews={chartViews}
          onChartViewChange={onChartViewChange}
          fullWidthChartIds={fullWidthChartIds}
          onLayoutChange={onLayoutChange}
        />
      )}
      {view === 'chart' && charts.length <= 1 && (
        <div className={styles.inner}>
          {charts[0] ? (
            <ChartRenderer
              key={charts[0].id}
              spec={charts[0].chartSpec}
              rows={charts[0].data.rows}
              truncated={charts[0].data.truncated}
              numericCategoryOrder={isGradeCategory(charts[0].chartSpec.categoryKey)}
              chartView={chartViews[charts[0].id]}
              onChartViewChange={(type) => onChartViewChange(charts[0].id, type)}
            />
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

import type { AnalyticsChart } from '@/entities/analytics';
import {
  createCsv,
  createMultiSheetWorkbook,
  createWorkbook,
  downloadResultFile,
  type ExportFormat,
} from '@/features/export-result';
import type { ChartRow } from '@/shared/ui/charts';
import { reportSheets, toExportCell } from './report-sheets';

export type ReportView = 'table' | 'chart' | 'text' | 'sql';

export function isReportView(value: string | null | undefined): value is ReportView {
  return value === 'table' || value === 'chart' || value === 'text' || value === 'sql';
}

export async function exportReportFile(options: {
  format: ExportFormat;
  executedSql: string;
  answerText: string;
  allColumns: readonly string[];
  visibleColumns: readonly string[];
  rows: readonly ChartRow[];
  charts: readonly AnalyticsChart[];
  primaryChartId?: string;
  onNotice: (message: string) => void;
}) {
  if (options.format === 'sql') {
    if (!options.executedSql.trim()) {
      options.onNotice('SQL-запрос для экспорта отсутствует.');
      return;
    }
    downloadResultFile(
      new Blob([options.executedSql], { type: 'application/sql;charset=utf-8' }),
      'metron-query.sql',
    );
    return;
  }

  const tableColumns = options.visibleColumns.length > 0 ? options.visibleColumns : options.allColumns;
  if (!options.charts.length && !tableColumns.length && !options.answerText.trim()) {
    options.onNotice('Сначала получите результат для экспорта.');
    return;
  }

  const columns = tableColumns.length > 0 ? tableColumns : ['Ответ'];
  const rows: readonly ChartRow[] = tableColumns.length > 0 ? options.rows : [{ Ответ: options.answerText }];

  if (options.format === 'xlsx') {
    try {
      const workbook = options.charts.length > 1
        ? await createMultiSheetWorkbook(reportSheets(options.charts, options.primaryChartId, options.visibleColumns))
        : await createWorkbook(columns, rows.map((row) => columns.map((key) => toExportCell(row[key]))));
      downloadResultFile(workbook, 'metron-report.xlsx');
    } catch {
      options.onNotice('Не удалось подготовить файл Excel.');
    }
    return;
  }

  downloadResultFile(createCsv(columns, rows), 'metron-report.csv');
}

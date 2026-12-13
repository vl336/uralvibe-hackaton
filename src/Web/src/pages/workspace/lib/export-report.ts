import { createCsv, createWorkbook, downloadResultFile, toExportCell, type ExportFormat } from '@/features/export-result';
import type { ChartRow } from '@/shared/ui/charts';

export type ReportView = 'table' | 'chart' | 'text' | 'sql';

export function isReportView(value: string | null | undefined): value is ReportView {
  return value === 'table' || value === 'chart' || value === 'text' || value === 'sql';
}

export function inferColumns(rows: readonly ChartRow[]): string[] {
  const keys = new Set<string>();
  for (const row of rows) {
    for (const key of Object.keys(row)) {
      keys.add(key);
    }
  }
  return Array.from(keys);
}

export async function exportReportFile(options: {
  format: ExportFormat;
  executedSql: string;
  answerText: string;
  allColumns: readonly string[];
  visibleColumns: readonly string[];
  rows: readonly ChartRow[];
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
  if (tableColumns.length === 0 && !options.answerText.trim()) {
    options.onNotice('Сначала получите результат для экспорта.');
    return;
  }

  const columns = tableColumns.length > 0 ? tableColumns : ['Ответ'];
  const rows: readonly ChartRow[] = tableColumns.length > 0 ? options.rows : [{ Ответ: options.answerText }];

  if (options.format === 'xlsx') {
    try {
      const cells = rows.map(row => columns.map(column => toExportCell(row[column])));
      downloadResultFile(await createWorkbook(columns, cells), 'metron-report.xlsx');
    } catch {
      options.onNotice('Не удалось подготовить файл Excel.');
    }
    return;
  }

  downloadResultFile(createCsv(columns, rows), 'metron-report.csv');
}

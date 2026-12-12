import { downloadResultFile } from '@/features/export-result';
import type { ChartRow } from '@/shared/ui/charts';

export type ReportView = 'table' | 'chart' | 'text' | 'sql';

export function isReportView(value: string | null | undefined): value is ReportView {
  return value === 'table' || value === 'chart' || value === 'text' || value === 'sql';
}

export function stripRechartsBlocks(text: string): string {
  return text.replace(/```recharts[\s\S]*?```/g, '').trim();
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

function escapeCsvCell(value: unknown): string {
  const raw = value == null ? '' : String(value);
  const safe = /^[=+\-@]/.test(raw) ? `'${raw}` : raw;
  if (/[;"\r\n]/.test(safe)) {
    return `"${safe.replace(/"/g, '""')}"`;
  }
  return safe;
}

export function exportReportFile(options: {
  format: 'csv' | 'sql';
  executedSql: string;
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

  if (options.allColumns.length === 0 || options.rows.length === 0) {
    options.onNotice('Нет табличных данных для экспорта в CSV.');
    return;
  }

  const cols = options.visibleColumns.length > 0 ? options.visibleColumns : options.allColumns;
  const header = cols.map(escapeCsvCell).join(';');
  const lines = options.rows.map((row) => cols.map((col) => escapeCsvCell(row[col])).join(';'));
  const csvBody = '\uFEFF' + [header, ...lines].join('\r\n');
  downloadResultFile(
    new Blob([csvBody], { type: 'text/csv;charset=utf-8' }),
    'metron-report.csv',
  );
}

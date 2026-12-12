import { createWorkbook, downloadResultFile, type ExportFormat } from '@/features/export-result';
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

function toExportCell(value: unknown): string | number | boolean | null {
  if (value == null) return null;
  if (typeof value === 'string' || typeof value === 'boolean') return value;
  if (typeof value === 'number' && Number.isFinite(value)) return value;
  return typeof value === 'object' ? JSON.stringify(value) ?? null : String(value);
}

function escapeCsvCell(value: ReturnType<typeof toExportCell>): string {
  const raw = value == null ? '' : String(value);
  const safe = typeof value === 'string' && /^[\s]*[=+\-@]/u.test(raw) ? `'${raw}` : raw;
  if (/[;"\r\n]/.test(safe)) {
    return `"${safe.replace(/"/g, '""')}"`;
  }
  return safe;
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
  const rows = tableColumns.length > 0
    ? options.rows.map((row) => columns.map((column) => toExportCell(row[column])))
    : [[options.answerText]];

  if (options.format === 'xlsx') {
    try {
      downloadResultFile(await createWorkbook(columns, rows), 'metron-report.xlsx');
    } catch {
      options.onNotice('Не удалось подготовить файл Excel.');
    }
    return;
  }

  const header = columns.map(escapeCsvCell).join(';');
  const lines = rows.map((row) => row.map(escapeCsvCell).join(';'));
  const csvBody = '\uFEFF' + [header, ...lines].join('\r\n');
  downloadResultFile(
    new Blob([csvBody], { type: 'text/csv;charset=utf-8' }),
    'metron-report.csv',
  );
}

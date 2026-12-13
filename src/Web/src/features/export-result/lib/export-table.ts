export function toExportCell(value: unknown): string | number | boolean | null {
  if (value == null) return null;
  if (typeof value === 'string' || typeof value === 'boolean') return value;
  if (typeof value === 'number' && Number.isFinite(value)) return value;
  return typeof value === 'object' ? JSON.stringify(value) ?? null : String(value);
}

function escapeCsvCell(value: ReturnType<typeof toExportCell>): string {
  const raw = value == null ? '' : String(value);
  const safe = typeof value === 'string' && /^\s*[=+\-@]/u.test(raw) ? "'" + raw : raw;
  return /[;"\r\n]/.test(safe) ? '"' + safe.replace(/"/g, '""') + '"' : safe;
}

export function createCsv(columns: readonly string[], rows: readonly Record<string, unknown>[]): Blob {
  const lines = [columns.map(escapeCsvCell).join(';')];
  for (const row of rows) {
    lines.push(columns.map(column => escapeCsvCell(toExportCell(row[column]))).join(';'));
  }
  return new Blob(['\uFEFF', lines.join('\r\n')], { type: 'text/csv;charset=utf-8' });
}

import type { Row } from 'write-excel-file/browser';

export type ExportCell = string | number | boolean | null;

export async function createWorkbook(columns: readonly string[], rows: readonly ExportCell[][]): Promise<Blob> {
  const { default: writeXlsxFile } = await import('write-excel-file/browser');
  const header: Row = columns.map((value) => ({ value, type: String, fontWeight: 'bold' }));
  const cells: Row[] = rows.map((row) => row.map((value) =>
    typeof value === 'string' ? { value, type: String } : value));
  return writeXlsxFile([header, ...cells], { sheet: 'Результат', stickyRowsCount: 1 }).toBlob();
}

import type { Row } from 'write-excel-file/browser';
import { createChartFeature, type WorkbookChart } from './workbook-chart';

export type ExportCell = string | number | boolean | null;

export async function createWorkbook(
  columns: readonly string[],
  rows: readonly ExportCell[][],
  chart?: WorkbookChart,
): Promise<Blob> {
  const { default: writeXlsxFile } = await import('write-excel-file/browser');
  const header: Row = columns.map((value) => ({ value, type: String, fontWeight: 'bold' }));
  const cells: Row[] = rows.map((row) => row.map((value) =>
    typeof value === 'string' ? { value, type: String } : value));
  const sheet = 'Результат';
  // Custom XLSX feature callbacks run on the calling thread.
  const options = chart ? { features: [createChartFeature(sheet, columns, rows, chart)], worker: false } : undefined;
  return writeXlsxFile([header, ...cells], { sheet, stickyRowsCount: 1 }, options).toBlob();
}

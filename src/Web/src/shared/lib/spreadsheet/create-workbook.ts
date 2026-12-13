import type { Row } from 'write-excel-file/browser';
import { createChartFeature, type WorkbookChart } from './workbook-chart';

export type ExportCell = string | number | boolean | null;

export async function createWorkbook(
  columns: readonly string[],
  rows: readonly ExportCell[][],
  chart?: WorkbookChart,
): Promise<Blob> {
  const { default: writeXlsxFile } = await import('write-excel-file/browser');
  const sheet = 'Результат';
  // Custom XLSX feature callbacks run on the calling thread.
  const options = chart ? { features: [createChartFeature(sheet, columns, rows, chart)], worker: false } : undefined;
  return writeXlsxFile(sheetRows(columns, rows), { sheet, stickyRowsCount: 1 }, options).toBlob();
}

function sheetRows(columns: readonly string[], rows: readonly ExportCell[][]): Row[] {
  const header: Row = columns.map((value) => ({ value, type: String, fontWeight: 'bold' }));
  const cells: Row[] = rows.map((row) => row.map((value) =>
    typeof value === 'string' ? { value, type: String } : value));
  return [header, ...cells];
}

export type WorkbookSheet = {
  title: string;
  subtitle?: string | null;
  columns: string[];
  rows: ExportCell[][];
};

export async function createMultiSheetWorkbook(sheets: WorkbookSheet[]): Promise<Blob> {
  const { default: writeXlsxFile } = await import('write-excel-file/browser');
  const pages = sheets.map(({ title, subtitle, columns, rows }, index) => {
    const name = title.replace(/[\\/:*?\[\]']/g, ' ').replace(/\s+/g, ' ').trim();
    const sheet = `${index + 1}. ${name || 'График'}`.slice(0, 31).trimEnd();
    const data = sheetRows(columns, rows);
    if (subtitle) data.unshift([{ type: String, value: subtitle }]);
    return { sheet, data, stickyRowsCount: subtitle ? 2 : 1 };
  });
  return writeXlsxFile(pages).toBlob();
}

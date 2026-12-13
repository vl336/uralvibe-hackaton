import type { DashboardSource, DashboardWidget } from '@/entities/dashboard';
import { maxPrintPages, printColumnGroups } from './print-layout.ts';

const rowsPerPage = 20;

export type Overflow = { sheets: number; visibleRows: number };
export type Appendix = {
  source: DashboardSource;
  title: string;
  groups: string[][];
  totalPages: number;
  pages: number;
};

export function tableColumns(source: DashboardSource) {
  const spec = source.kind === 'chart' ? source.chartSpec : null;
  if (!spec) return source.columns?.length ? source.columns : Object.keys(source.rows?.[0] ?? {});
  const series = spec.type === 'donut' ? spec.series.slice(0, 1) : spec.series;
  return [spec.categoryKey, ...series.map(item => item.dataKey)];
}

export function planAppendices(
  grid: DashboardWidget[][],
  sources: Map<string, DashboardSource>,
  overflow: Map<string, Overflow>,
) {
  const items = new Map<string, Appendix>();
  let available = maxPrintPages - grid.length;
  if (available <= 0) return items;

  for (const widget of grid.flat()) {
    const source = sources.get(widget.sourceId);
    const extra = overflow.get(widget.id);
    if (!source || !extra || items.has(source.id)) continue;
    const groups = printColumnGroups(tableColumns(source));
    const totalPages = groups.length
      ? groups.length * Math.ceil((source.rows?.length ?? 0) / rowsPerPage)
      : extra.sheets;
    items.set(source.id, { source, title: widget.title || source.title, groups, totalPages, pages: 0 });
  }

  // По одному листу каждому источнику за круг. Копии виджета используют одно приложение.
  while (available > 0) {
    const before = available;
    for (const item of items.values()) {
      if (item.pages === item.totalPages) continue;
      item.pages++;
      if (--available === 0) break;
    }
    if (available === before) break;
  }
  return items;
}

export function tableSlice(item: Appendix, page: number) {
  const total = item.source.rows?.length ?? 0;
  const parts = item.groups.length;
  const offset = Math.floor(page / parts) * rowsPerPage;
  const part = page % parts;
  const end = Math.min(offset + rowsPerPage, total);
  return { columns: item.groups[part], part, offset, end, total };
}

export function appendixNote(item: Appendix) {
  if (!item.pages) return '';
  const count = item.source.rows?.length ?? 0;
  if (!item.groups.length) return item.pages < item.totalPages ? 'Продолжение на дашборде' : 'Подробнее в приложении';
  if (item.pages < item.totalPages) {
    const printed = Math.min(Math.ceil(item.pages / item.groups.length) * rowsPerPage, count);
    if (printed === count) return 'Часть столбцов в приложении';
    return `В приложении ${printed} из ${count} строк`;
  }
  return 'Подробнее в приложении';
}

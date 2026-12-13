import type { DashboardWidget } from '@/entities/dashboard';

// В альбомный A4 входят восемь рядов сетки с учётом шапки и полей.
const pageRows = 8;
export const maxPrintPages = 10;

export function printGrid(widgets: readonly DashboardWidget[]) {
  const all = printPages(widgets);
  return { pages: all.slice(0, maxPrintPages), total: all.length };
}

export function printPages(widgets: readonly DashboardWidget[]): DashboardWidget[][] {
  const pages: DashboardWidget[][] = [];
  let page: DashboardWidget[] = [];
  let top = 0;
  const sorted = [...widgets].sort((a, b) => a.y - b.y || a.x - b.x);
  const lines = new Map<number, DashboardWidget[]>();
  for (const widget of sorted) {
    const line = lines.get(widget.y) ?? [];
    line.push(widget);
    lines.set(widget.y, line);
  }

  for (const [y, line] of lines) {
    // Не разделяем строку из нескольких карточек разной высоты.
    const tallest = Math.max(...line.map((item) => item.h));
    if (!page.length || y - top + tallest > pageRows) {
      top = y;
      page = [];
      pages.push(page);
    }
    for (const widget of line) {
      page.push({ ...widget, y: y - top, h: Math.min(widget.h, pageRows) });
    }
  }
  return pages;
}

// В широкой таблице повторяем первый столбец для сопоставления строк между частями.
export function printColumnGroups(columns: readonly string[]): string[][] {
  const groups: string[][] = [];
  if (!columns.length) return groups;
  if (columns.length <= 8) return [[...columns]];
  const count = Math.ceil((columns.length - 1) / 7);
  const size = Math.ceil((columns.length - 1) / count);
  for (let index = 1; index < columns.length; index += size) {
    groups.push([columns[0], ...columns.slice(index, index + size)]);
  }
  return groups;
}

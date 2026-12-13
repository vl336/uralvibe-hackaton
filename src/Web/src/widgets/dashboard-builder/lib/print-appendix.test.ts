import assert from 'node:assert/strict';
import test from 'node:test';
import type { DashboardSource, DashboardWidget } from '@/entities/dashboard';
import { appendixNote, planAppendices, tableSlice } from './print-appendix.ts';
import { printGrid } from './print-layout.ts';

function widget(id: string, y = 0, sourceId = id): DashboardWidget {
  return { id, sourceId, title: id, x: 0, y, w: 12, h: 2 };
}

function table(id: string, length: number, width = 3): DashboardSource {
  const columns = Array.from({ length: width }, (_, index) => String(index));
  return { id, title: id, resultId: 'result', question: '', kind: 'table', columns, rows: Array(length).fill({}) };
}

function plan(widgets: DashboardWidget[], data: DashboardSource[], sheets = 1) {
  const { pages } = printGrid(widgets);
  const sources = new Map(data.map(source => [source.id, source]));
  const overflow = new Map(widgets.map(item => [item.id, { sheets, visibleRows: 4 }]));
  const items = [...planAppendices(pages, sources, overflow).values()];
  assert.ok(pages.length + items.reduce((sum, item) => sum + item.pages, 0) <= 10);
  return items;
}

test('таблица на 500 экранов занимает максимум девять листов после дашборда', () => {
  const [item] = plan([widget('a')], [table('a', 4000)]);
  assert.equal(item.pages, 9);
  assert.equal(appendixNote(item), 'В приложении 180 из 4000 строк');
  assert.equal(tableSlice(item, 0).offset, 0);
  assert.equal(tableSlice(item, 8).offset, 160);
  assert.equal(tableSlice(item, 8).end, 180);
});

test('без сокращения доступны все 30 строк, на втором листе остаются последние 10', () => {
  const [item] = plan([widget('a')], [table('a', 30)]);
  assert.equal(item.pages, 2);
  assert.equal(item.totalPages, 2);
  assert.deepEqual([tableSlice(item, 1).offset, tableSlice(item, 1).end], [20, 30]);
});

test('первые десять листов сетки имеют приоритет над приложениями', () => {
  const widgets = Array.from({ length: 14 }, (_, i) => ({ ...widget(String(i), i * 8), h: 8 }));
  const { pages, total } = printGrid(widgets);
  assert.equal(total, 14);
  assert.equal(pages.length, 10);
  assert.equal(pages.at(-1)?.[0].id, '9');
  assert.deepEqual(plan(widgets, [table('0', 4000)]), []);
});

test('листы делятся поровну, дубликат и короткая таблица не занимают лишнее место', () => {
  const items = plan(
    [widget('a'), widget('copy', 2, 'a'), widget('b', 4), widget('c', 6)],
    [table('a', 4000), table('b', 4), table('c', 4000)],
  );
  assert.deepEqual(items.map(item => item.pages), [4, 1, 4]);
});

test('широкая таблица повторяет те же строки для каждой группы столбцов', () => {
  const [wide] = plan([widget('a')], [table('a', 4000, 19)]);
  assert.equal(wide.groups.length, 3);
  assert.equal(appendixNote(wide), 'В приложении 60 из 4000 строк');
  assert.equal(tableSlice(wide, 2).offset, 0);
  assert.equal(tableSlice(wide, 3).offset, 20);
  assert.equal(tableSlice(wide, 8).end, 60);
  assert.equal(tableSlice(wide, 8).columns[0], '0');
});

test('длинный текст делит общий лимит с таблицей', () => {
  const items = plan([widget('text'), widget('a', 2)], [
    { id: 'text', resultId: 'result', title: 'Вывод', kind: 'text', question: '', text: 'Текст' },
    table('a', 4000),
  ], 50);
  assert.deepEqual(items.map(item => item.pages), [5, 4]);
  assert.equal(appendixNote(items[0]), 'Продолжение на дашборде');
});

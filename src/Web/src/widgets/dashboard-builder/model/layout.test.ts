import assert from 'node:assert/strict';
import test from 'node:test';
import type { DashboardSource, DashboardWidget } from '@/entities/dashboard';
import { appendWidget, columns, duplicateWidget, intersects, place } from './layout.ts';

const source: DashboardSource = {
  id: 'result:chart:1', kind: 'chart', question: 'Сколько сотрудников?', title: 'Численность', resultId: 'result',
};

function checkGrid(items: DashboardWidget[]) {
  for (const [index, item] of items.entries()) {
    assert.ok(item.x >= 0 && item.y >= 0 && item.x + item.w <= columns);
    assert.ok(!items.slice(index + 1).some(other => intersects(item, other)));
  }
  assert.equal(new Set(items.map(item => item.id)).size, items.length);
}

test('две диаграммы помещаются рядом, копия со своим id занимает следующий ряд', () => {
  const pair = appendWidget(appendWidget([], source), source);
  const items = duplicateWidget(pair, pair[0]);
  assert.deepEqual(items.map(item => [item.x, item.y]), [[0, 0], [6, 0], [0, 4]]);
  assert.equal(items[2].sourceId, items[0].sourceId);
  checkGrid(items);
});

test('широкая таблица сдвигает только пересекающиеся карточки, включая цепочку ниже', () => {
  const first = appendWidget([], { ...source, kind: 'table' });
  const second = appendWidget(first, source);
  const third = appendWidget(second, source, { x: 6, y: 4 });
  const items = appendWidget(third, source, { x: 0, y: 10 });
  const next = place(items, { ...items[0], w: 12, h: 8 });
  assert.deepEqual(next.map(item => item.y), [0, 8, 12, 10]);
  assert.deepEqual(items.map(item => item.y), [0, 0, 4, 10]);
  checkGrid(next);
});

test('явная позиция сохраняется, даже когда выше есть место', () => {
  const first = appendWidget([], source, { x: 2, y: 7 });
  const next = appendWidget(first, { ...source, kind: 'kpi' });
  assert.deepEqual(next.map(item => [item.x, item.y, item.w, item.h]), [[2, 7, 6, 4], [0, 0, 3, 2]]);
  checkGrid(next);
});

test('перетаскивание на соседнюю диаграмму меняет их местами и оставляет нижний ряд на месте', () => {
  const first = appendWidget(appendWidget([], source), source);
  const items = appendWidget(appendWidget(first, source), source);
  const next = place(items, { ...items[0], x: 6 });
  assert.deepEqual(next.map(item => [item.x, item.y]), [[6, 0], [0, 0], [0, 4], [6, 4]]);
  checkGrid(next);
});

test('перенос и растягивание нескольких карточек не создают наложений', () => {
  let items: DashboardWidget[] = [];
  for (let i = 0; i < 16; i++) items = appendWidget(items, source);
  for (let i = 0; i < 80; i++) {
    const w = 2 + i % 11;
    const h = 2 + (3 * i) % 23;
    items = place(items, { ...items[i % items.length], w, h, x: i % (13 - w), y: i % 14 });
    checkGrid(items);
  }
});

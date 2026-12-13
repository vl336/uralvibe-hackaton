import assert from 'node:assert/strict';
import test from 'node:test';
import { chartSlots, hasLayoutChanged, placeChart, resizeChart } from './chart-layout.ts';
import { filterRows } from './report-charts.ts';

const initial = { chartOrder: ['a', 'b', 'c'], fullWidthChartIds: ['c'] };

test('перетаскивание к правому или левому краю объединяет два широких графика в строку', () => {
  const stacked = resizeChart(initial, 'a');
  assert.deepEqual([...chartSlots(stacked).values()], ['wide', 'wide', 'wide']);
  const right = placeChart(stacked, 'b', 'a', 'right');
  assert.deepEqual(right, initial);
  const left = placeChart(stacked, 'b', 'a', 'left');
  assert.deepEqual(left.chartOrder, ['b', 'a', 'c']);
  assert.deepEqual([...chartSlots(left).values()], ['left', 'right', 'wide']);
});

test('перенос между строками сохраняет все ID и расширяет оставшийся график', () => {
  const next = placeChart(initial, 'a', 'c', 'left');
  assert.deepEqual(next, { chartOrder: ['b', 'a', 'c'], fullWidthChartIds: ['b'] });
  const detached = placeChart(next, 'c', 'a', 'before');
  assert.deepEqual(detached.chartOrder, ['b', 'c', 'a']);
  assert.deepEqual([...chartSlots(detached).values()], ['wide', 'wide', 'wide']);
  assert.deepEqual(placeChart(initial, 'a', 'b', 'after').chartOrder, ['b', 'a', 'c']);
  assert.deepEqual(initial.chartOrder, ['a', 'b', 'c']);
});

test('размеры привязаны к местам при обмене, изменение только ширины требует сохранения', () => {
  const swapped = placeChart(initial, 'c', 'a', 'swap');
  assert.deepEqual(swapped, { chartOrder: ['c', 'b', 'a'], fullWidthChartIds: ['a'] });
  assert.equal(hasLayoutChanged(initial, placeChart(swapped, 'a', 'c', 'swap')), false);
  const narrow = resizeChart(initial, 'c');
  assert.equal(chartSlots(narrow).get('c'), 'single');
  assert.equal(hasLayoutChanged(initial, narrow), true);
  assert.deepEqual([...chartSlots(placeChart(narrow, 'b', 'c', 'right')).values()], ['wide', 'left', 'right']);
});

test('фильтр затрагивает только наборы со своей колонкой', () => {
  const divisions = [{ division: 'Прокат', count: 40 }, { division: 'Сталь', count: 35 }];
  const months = [{ month: 'Май', count: 75 }];
  assert.deepEqual(filterRows(divisions, 'division', 'сталь'), [divisions[1]]);
  assert.equal(filterRows(months, 'division', 'сталь'), months);
  assert.deepEqual(filterRows(divisions, 'division', 'Май'), []);
});

test('перемещение не меняет заданную ширину графиков в других строках', () => {
  const layout = { chartOrder: ['a', 'b', 'c', 'd'], fullWidthChartIds: ['b', 'c', 'd'] };
  const moved = placeChart(layout, 'd', 'c', 'left');
  assert.deepEqual([...chartSlots(moved).values()], ['single', 'wide', 'left', 'right']);
});

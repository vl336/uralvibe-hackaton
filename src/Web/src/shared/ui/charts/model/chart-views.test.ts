import assert from 'node:assert/strict';
import test from 'node:test';
import type { ChartSpec } from './chart-spec.ts';
import { DISPLAY_CATEGORY_KEY, prepareCartesianRows } from './chart-adaptation.ts';
import { getChartViewMenuForData, getChartViews } from './chart-views.ts';

const spec: ChartSpec = {
  version: 1, type: 'bar', title: 'Показатель', categoryKey: 'category',
  series: [{ dataKey: 'count', label: 'Количество' }],
};
const bars = ['bar', 'horizontal-bar'];
const trends = ['line', 'area'];
const slices = ['donut', 'pie'];
const departments = [{ category: 'Отдел А', count: 10 }, { category: 'Отдел Б', count: 20 }];
const months = [{ category: '2025-01', count: 10 }, { category: '2025-02', count: 20 }];

test('only ordered categories offer a trend, only parts of a whole offer slices', () => {
  assert.deepEqual(getChartViews(spec, departments, false), bars);
  assert.deepEqual(getChartViews({ ...spec, type: 'donut' }, departments, false), [...bars, ...slices]);
  assert.deepEqual(getChartViews(spec, months, false), [...bars, ...trends]);
  assert.deepEqual(getChartViews({ ...spec, partsOfWhole: true }, months, false), [...bars, ...trends, ...slices]);
  assert.deepEqual(getChartViews({ ...spec, type: 'donut' }, months, false), [...bars, ...trends, ...slices]);
});

test('a new circular view requires one complete nonnegative series with distinct categories', () => {
  const whole = { ...spec, partsOfWhole: true };
  assert.deepEqual(getChartViews(whole, months, true), [...bars, ...trends]);
  assert.deepEqual(getChartViews(whole, [{ ...months[0], count: -1 }, months[1]], false), [...bars, ...trends]);
  assert.deepEqual(getChartViews(whole, [months[0], months[0]], false), bars);
  assert.deepEqual(getChartViews(whole, [{ ...months[0], count: null }, months[1]], false), [...bars, ...trends]);
  assert.deepEqual(getChartViews({ ...whole, series: [...spec.series, { dataKey: 'other', label: 'Другое' }] },
    months, false), [...bars, ...trends]);
});

test('ordered numeric categories offer a line and are sorted numerically', () => {
  const grades = [{ category: '10', count: 15 }, { category: 2, count: 42 }, { category: 1, count: 33 }];
  assert.deepEqual(getChartViews(spec, grades, false), bars);
  assert.deepEqual(getChartViews(spec, grades, false, true), [...bars, ...trends]);
  assert.deepEqual(getChartViews(spec, [grades[0], grades[0]], false, true), bars);
  const { data } = prepareCartesianRows(grades, { ...spec, type: 'line' }, true);
  assert.deepEqual(data.map((row) => row[DISPLAY_CATEGORY_KEY]), ['1', '2', '10']);
});

test('chart view menu keeps a compatible selection and falls back when data changes', () => {
  const saved = { ...spec, partsOfWhole: true };
  const choices: string[] = [];
  const onChange = (value: string) => choices.push(value);
  const [whole] = getChartViewMenuForData(saved, months, false, false, 'pie', onChange);
  assert.equal(whole.items.find(item => item.selected)?.id, 'pie');
  whole.items.find(item => item.id === 'pie')?.onSelect();
  whole.items.find(item => item.id === 'line')?.onSelect();
  assert.deepEqual(choices, ['line']);

  const [partial] = getChartViewMenuForData(saved, months, true, false, 'pie', onChange);
  assert.equal(partial.items.find(item => item.selected)?.id, 'bar');
  assert.equal(partial.items.some(item => item.id === 'pie'), false);
  assert.deepEqual(getChartViewMenuForData(saved, [], false, false, 'pie', onChange), []);
});

test('chart view menu marks the actual automatic orientation and respects an explicit override', () => {
  const horizontal = { ...spec, orientation: 'horizontal' as const };
  const [automatic] = getChartViewMenuForData(horizontal, departments, false, false, undefined, () => {});
  assert.equal(automatic.items.find(item => item.selected)?.id, 'horizontal-bar');
  const [vertical] = getChartViewMenuForData(horizontal, departments, false, false, 'bar', () => {});
  assert.equal(vertical.items.find(item => item.selected)?.id, 'bar');
});

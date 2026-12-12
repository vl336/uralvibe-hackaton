import assert from 'node:assert/strict';
import test from 'node:test';
import {
  computeNumericDomain,
  formatAxisTick,
  formatCategoryTick,
  hasNumericData,
  prepareCartesianRows,
  prepareDonutData,
  shouldUseHorizontalBar,
  toChartNumber,
} from './chart-adaptation.ts';
import type { ChartSpec } from './chart-spec.ts';

test('toChartNumber handles numbers, Russian formatted strings, and invalid values', () => {
  assert.equal(toChartNumber(42), 42);
  assert.equal(toChartNumber('1 234,56'), 1234.56);
  assert.equal(toChartNumber(''), null);
  assert.equal(toChartNumber(NaN), null);
  assert.equal(toChartNumber(Infinity), null);
  assert.equal(toChartNumber('abc'), null);
});

test('hasNumericData detects all-null or non-numeric datasets', () => {
  const series = [{ dataKey: 'count', label: 'Кол-во' }];
  assert.equal(hasNumericData([{ count: null }, { count: 'n/a' }], series), false);
  assert.equal(hasNumericData([{ count: null }, { count: 0 }], series), true);
});

test('prepareDonutData preserves color indices when QualityBreakdown has 0% or 100%', () => {
  const spec: ChartSpec = {
    version: 1,
    type: 'donut',
    title: 'Качество ответов',
    categoryKey: 'label',
    series: [{ dataKey: 'count', label: 'Ответы' }],
  };
  const rows = [
    { label: 'Верно', count: 0 },
    { label: 'С ошибкой', count: 5 },
  ];
  const result = prepareDonutData(rows, spec, {
    donutColors: ['var(--chart-positive)', 'var(--chart-negative)'],
    isSummary: true,
  });

  assert.equal(result.kind, 'pie');
  if (result.kind === 'pie') {
    assert.equal(result.slices.length, 1);
    assert.equal(result.slices[0].name, 'С ошибкой');
    assert.equal(result.slices[0].color, 'var(--chart-negative)');
    assert.equal(result.slices[0].share, 1);
  }
});

test('prepareDonutData groups 7..12 categories into top-6 + Прочее with neutral color', () => {
  const spec: ChartSpec = {
    version: 1,
    type: 'donut',
    title: 'Отделы',
    categoryKey: 'dept',
    series: [{ dataKey: 'count', label: 'Сотрудники' }],
  };
  const rows = Array.from({ length: 9 }, (_, i) => ({
    dept: `Отдел ${i + 1}`,
    count: (9 - i) * 10,
  }));

  const result = prepareDonutData(rows, spec);
  assert.equal(result.kind, 'pie');
  if (result.kind === 'pie') {
    assert.equal(result.slices.length, 7);
    assert.equal(result.groupedOtherCount, 3);
    assert.equal(result.slices[6].name, 'Прочее');
    assert.equal(result.slices[6].color, 'var(--chart-neutral)');
    assert.equal(result.slices[6].value, 60);
  }
});

test('prepareDonutData auto-switches to bar when >12 categories unless forcePie is set', () => {
  const spec: ChartSpec = {
    version: 1,
    type: 'donut',
    title: 'Должности',
    categoryKey: 'role',
    series: [{ dataKey: 'count', label: 'Сотрудники' }],
  };
  const rows = Array.from({ length: 42 }, (_, i) => ({
    role: `Должность ${i + 1}`,
    count: 42 - i,
  }));

  const autoResult = prepareDonutData(rows, spec);
  assert.deepEqual(autoResult, {
    kind: 'bar-fallback',
    reason: 'too-many-categories',
    canSwitchToPie: true,
  });

  const forcedPie = prepareDonutData(rows, spec, { forcePie: true });
  assert.equal(forcedPie.kind, 'pie');
  if (forcedPie.kind === 'pie') {
    assert.equal(forcedPie.slices.length, 7);
    assert.equal(forcedPie.groupedOtherCount, 36);
  }
});

test('prepareDonutData falls back to bar on negative values', () => {
  const spec: ChartSpec = {
    version: 1,
    type: 'donut',
    title: 'Баланс',
    categoryKey: 'name',
    series: [{ dataKey: 'val', label: 'Значение' }],
  };
  const result = prepareDonutData(
    [
      { name: 'A', val: 10 },
      { name: 'B', val: -5 },
    ],
    spec,
  );
  assert.deepEqual(result, {
    kind: 'bar-fallback',
    reason: 'negative-or-zero',
    canSwitchToPie: false,
  });
});

test('computeNumericDomain avoids zero baseline for narrow line ranges and handles flat lines', () => {
  const spec: ChartSpec = {
    version: 1,
    type: 'line',
    title: 'Динамика',
    categoryKey: 'date',
    series: [{ dataKey: 'val', label: 'Численность' }],
  };
  const { data } = prepareCartesianRows(
    [
      { date: '2025-01-03', val: 6354 },
      { date: '2025-01-01', val: 5990 },
      { date: '2025-01-02', val: 6120 },
    ],
    spec,
  );

  // Also verifies chronological sorting of ISO dates
  assert.equal(data[0].date, '2025-01-01');
  assert.equal(data[2].date, '2025-01-03');

  const [minDomain, maxDomain] = computeNumericDomain(data, spec.series, 'line');
  assert.equal(typeof minDomain, 'number');
  assert.equal(typeof maxDomain, 'number');
  assert.ok((minDomain as number) > 5900 && (minDomain as number) < 5990);
  assert.ok((maxDomain as number) > 6354);

  const flatData = prepareCartesianRows(
    [
      { date: '2025-01-01', val: 100 },
      { date: '2025-01-02', val: 100 },
    ],
    spec,
  ).data;
  const [flatMin, flatMax] = computeNumericDomain(flatData, spec.series, 'line');
  assert.ok((flatMin as number) < 100 && (flatMax as number) > 100);
});

test('computeNumericDomain includes 0 for bar charts including all-negative series', () => {
  const spec: ChartSpec = {
    version: 1,
    type: 'bar',
    title: 'Отклонение',
    categoryKey: 'cat',
    series: [{ dataKey: 'val', label: 'Дельта' }],
  };
  const allNeg = prepareCartesianRows(
    [
      { cat: 'A', val: -50 },
      { cat: 'B', val: -10 },
    ],
    spec,
  ).data;
  assert.deepEqual(computeNumericDomain(allNeg, spec.series, 'bar'), ['auto', 0]);

  const mixed = prepareCartesianRows(
    [
      { cat: 'A', val: -20 },
      { cat: 'B', val: 30 },
    ],
    spec,
  ).data;
  const [mMin, mMax] = computeNumericDomain(mixed, spec.series, 'bar');
  assert.ok((mMin as number) < -20 && (mMax as number) > 30);
});

test('prepareCartesianRows disambiguates duplicate categories and formats ISO dates', () => {
  const spec: ChartSpec = {
    version: 1,
    type: 'bar',
    title: 'Дубли',
    categoryKey: 'cat',
    series: [{ dataKey: 'val', label: 'Значение' }],
  };
  const { data, labelMap } = prepareCartesianRows(
    [
      { cat: null, val: 10 },
      { cat: null, val: 20 },
    ],
    spec,
  );
  assert.notEqual(data[0].__metronCategoryKey, data[1].__metronCategoryKey);
  assert.equal(labelMap.get(data[0].__metronCategoryKey), '—');
  assert.equal(labelMap.get(data[1].__metronCategoryKey), '—');

  assert.equal(formatCategoryTick('2025-03-15T00:00:00Z'), '15.03.2025');
  assert.equal(formatCategoryTick('2025-03'), '03.2025');
  assert.ok(formatAxisTick(1250000).includes('млн'));
});

test('shouldUseHorizontalBar switches dense vertical bars to horizontal', () => {
  const spec: ChartSpec = {
    version: 1,
    type: 'bar',
    orientation: 'vertical',
    title: 'Категории',
    categoryKey: 'cat',
    series: [{ dataKey: 'val', label: 'Кол-во' }],
  };
  const rows = Array.from({ length: 15 }, (_, i) => ({ cat: `Категория ${i}`, val: i + 1 }));
  const { data } = prepareCartesianRows(rows, spec);
  assert.equal(shouldUseHorizontalBar(spec, data), true);
});

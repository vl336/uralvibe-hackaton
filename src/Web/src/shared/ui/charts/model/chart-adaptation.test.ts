import assert from 'node:assert/strict';
import test from 'node:test';
import {
  computeNumericDomain,
  formatAxisTick,
  formatCategoryTick,
  hasNumericData,
  parseDateTimestamp,
  prepareCartesianRows,
  prepareDonutBarRows,
  prepareDonutData,
  shouldUseHorizontalBar,
  toChartNumber,
  visibleChartSeries,
  visibleDonutData,
} from './chart-adaptation.ts';
import type { ChartSpec } from './chart-spec.ts';

test('hiding a series keeps styling, drops its scale and allows restoring the full chart', () => {
  const series = [
    { dataKey: 'budget', label: 'Сумма' },
    { dataKey: 'amount', label: 'Сумма' },
  ];
  const spec: ChartSpec = { version: 1, type: 'bar', title: 'План', categoryKey: 'month', series };
  const rows = [{ month: 'Январь', budget: -300, amount: 12 }];
  const visible = visibleChartSeries(series, (key) => key !== 'budget');
  assert.equal(visible.length, 1);
  assert.equal(visible[0].styleIndex, 1);
  const { data, hasNegative } = prepareCartesianRows(rows, { ...spec, series: visible });
  assert.equal(hasNegative, false);
  assert.deepEqual(computeNumericDomain(data, visible, 'bar'), [0, 'auto']);
  assert.equal('budget' in data[0], false);
  assert.deepEqual(visibleChartSeries(series, () => false), []);
  const restored = visibleChartSeries(series, () => true);
  assert.equal(prepareCartesianRows(rows, { ...spec, series: restored }).hasNegative, true);
  assert.equal(rows[0].budget, -300);
});

test('donut toggles use stable category IDs and percentages of visible values only', () => {
  const spec: ChartSpec = {
    version: 1, type: 'donut', title: 'Доли', categoryKey: 'category',
    series: [{ dataKey: 'value', label: 'Число' }],
  };
  const rows = [
    { category: 'А', value: 40 }, { category: 'Б', value: 30 }, { category: 'В', value: 10 },
  ];
  const result = prepareDonutData(rows, spec);
  assert.equal(result.kind, 'pie');
  const hidden = result.slices[0].id;
  const filtered = visibleDonutData(result.slices, (id) => id !== hidden);
  assert.equal(filtered.total, 40);
  assert.deepEqual(filtered.visible.map((slice) => slice.share), [0.75, 0.25]);
  assert.equal(filtered.visible[0].color, result.slices[1].color);
  assert.equal(filtered.legend.length, 3);
  assert.equal(result.slices[0].share, 0.5);
  const none = visibleDonutData(result.slices, () => false);
  assert.equal(none.total, 0);
  assert.deepEqual(none.visible, []);
  assert.ok(none.legend.every((slice) => slice.share === 0));
  assert.deepEqual(visibleDonutData(result.slices, () => true).visible, result.slices);
  const sorted = prepareDonutData([...rows].reverse(), spec);
  assert.equal(sorted.kind, 'pie');
  assert.equal(sorted.slices[2].id, hidden);
});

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

test('prepareDonutData preserves original color index when first row is zero without donutSummary', () => {
  const spec: ChartSpec = {
    version: 1,
    type: 'donut',
    title: 'Статусы',
    categoryKey: 'label',
    series: [{ dataKey: 'count', label: 'Кол-во' }],
  };
  const result = prepareDonutData(
    [
      { label: 'Пусто', count: 0 },
      { label: 'Активно', count: 10 },
    ],
    spec,
  );
  assert.equal(result.kind, 'pie');
  if (result.kind === 'pie') {
    assert.equal(result.slices[0].color, 'var(--chart-series-02)');
  }
});

test('prepareDonutData groups 7..12 categories into top-6 + Прочее with unique id even if Прочее exists', () => {
  const spec: ChartSpec = {
    version: 1,
    type: 'donut',
    title: 'Отделы',
    categoryKey: 'dept',
    series: [{ dataKey: 'count', label: 'Сотрудники' }],
  };
  const rows = [
    { dept: 'Прочее', count: 100 },
    ...Array.from({ length: 8 }, (_, i) => ({
      dept: `Отдел ${i + 1}`,
      count: (8 - i) * 10,
    })),
  ];

  const result = prepareDonutData(rows, spec);
  assert.equal(result.kind, 'pie');
  if (result.kind === 'pie') {
    assert.equal(result.slices.length, 7);
    assert.equal(result.groupedOtherCount, 3);
    assert.equal(result.slices[6].name, 'Прочее');
    assert.equal(result.slices[6].id, '__other__');
    assert.equal(result.slices[6].color, 'var(--chart-neutral)');
    const ids = new Set(result.slices.map((s) => s.id));
    assert.equal(ids.size, result.slices.length);
    const filtered = visibleDonutData(result.slices, (id) => id !== '__other__');
    assert.equal(filtered.visible.length, 6);
    assert.equal(filtered.visible[0].name, 'Прочее');
    assert.equal(filtered.total, result.total - result.slices[6].value);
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

test('prepareDonutData falls back to bar on negative or all-zero values', () => {
  const spec: ChartSpec = {
    version: 1,
    type: 'donut',
    title: 'Баланс',
    categoryKey: 'name',
    series: [{ dataKey: 'val', label: 'Значение' }],
  };
  assert.deepEqual(
    prepareDonutData(
      [
        { name: 'A', val: 10 },
        { name: 'B', val: -5 },
      ],
      spec,
    ),
    {
      kind: 'bar-fallback',
      reason: 'negative-or-zero',
      canSwitchToPie: false,
    },
  );
  assert.deepEqual(
    prepareDonutData(
      [
        { name: 'A', val: 0 },
        { name: 'B', val: 0 },
      ],
      spec,
    ),
    {
      kind: 'bar-fallback',
      reason: 'negative-or-zero',
      canSwitchToPie: false,
    },
  );
});

test('prepareDonutBarRows aggregates duplicates and sorts descending', () => {
  const spec: ChartSpec = {
    version: 1,
    type: 'donut',
    title: 'Отделы',
    categoryKey: 'dept',
    series: [{ dataKey: 'count', label: 'Кол-во' }],
  };
  const { data } = prepareDonutBarRows(
    [
      { dept: 'А', count: 5 },
      { dept: 'Б', count: 20 },
      { dept: 'А', count: 10 },
    ],
    spec,
  );
  assert.equal(data.length, 2);
  assert.equal(data[0].dept, 'Б');
  assert.equal(data[0].count, 20);
  assert.equal(data[1].dept, 'А');
  assert.equal(data[1].count, 15);
});

test('computeNumericDomain avoids zero baseline for narrow line ranges and handles fractional flat lines', () => {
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

  assert.equal(data[0].date, '2025-01-01');
  assert.equal(data[2].date, '2025-01-03');

  const [minDomain, maxDomain] = computeNumericDomain(data, spec.series, 'line');
  assert.ok((minDomain as number) > 5900 && (minDomain as number) < 5990);
  assert.ok((maxDomain as number) > 6354);

  const flatSmall = prepareCartesianRows(
    [
      { date: '2025-01-01', val: 0.02 },
      { date: '2025-01-02', val: 0.02 },
    ],
    spec,
  ).data;
  const [fMin, fMax] = computeNumericDomain(flatSmall, spec.series, 'line');
  assert.ok((fMin as number) >= 0.01 && (fMax as number) <= 0.03);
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

test('prepareCartesianRows disambiguates duplicate categories without colliding with A__2 and formats dates safely', () => {
  const spec: ChartSpec = {
    version: 1,
    type: 'bar',
    title: 'Дубли',
    categoryKey: 'cat',
    series: [{ dataKey: 'val', label: 'Значение' }],
  };
  const { data, labelMap } = prepareCartesianRows(
    [
      { cat: 'A', val: 10 },
      { cat: 'A', val: 20 },
      { cat: 'A__2', val: 30 },
    ],
    spec,
  );
  const keys = new Set(data.map((d) => d.__metronCategoryKey));
  assert.equal(keys.size, 3);
  assert.equal(labelMap.get(data[0].__metronCategoryKey), 'A');
  assert.equal(labelMap.get(data[1].__metronCategoryKey), 'A');
  assert.equal(labelMap.get(data[2].__metronCategoryKey), 'A__2');

  assert.equal(parseDateTimestamp('2025-14'), null);
  assert.equal(formatCategoryTick('2025-14'), '2025-14');
  assert.equal(formatCategoryTick('2025-03-15T00:00:00Z'), '15.03.2025');
  assert.equal(formatCategoryTick('2025-03-15T10:30:00Z'), '15.03.2025 10:30');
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

test('Integer series keep whole axis bounds, decimal series retain precision', () => {
  const values = [57, 72].map((count) => ({
    __metronCategoryKey: String(count), __metronCategoryLabel: String(count), count,
  }));
  const series = [{ dataKey: 'count', label: 'Принято' }];
  assert.deepEqual(computeNumericDomain(values, series, 'line'), [55, 74]);
  assert.deepEqual(computeNumericDomain(values, series, 'area'), [55, 74]);
  values[0].count = 57.5;
  assert.ok(computeNumericDomain(values, series, 'line').some((tick) => !Number.isInteger(tick)));
});

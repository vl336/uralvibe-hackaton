import assert from 'node:assert/strict';
import test from 'node:test';
import type { AnalyticsChart } from '@/entities/analytics';
import { filterChart, orderCharts } from '../model/report-charts.ts';
import { reportTable } from '../model/report-table.ts';
import { reportSheets } from './report-sheets.ts';

function chart(key: string): AnalyticsChart {
  return {
    id: key,
    chartSpec: {
      version: 1, type: 'bar', title: 'Численность', subtitle: 'Сотрудники', categoryKey: key,
      series: [{ dataKey: 'count', label: 'Чел.' }],
    },
    data: { rows: [{ [key]: 'А', count: 10 }, { [key]: 'Б', count: 20 }], truncated: false },
  };
}

test('MissingColumnShowsFilterNotice', () => {
  const monthly = chart('month');
  const unfiltered = filterChart(monthly, 'department', 'А');
  assert.match(unfiltered.chartSpec.subtitle ?? '', /Фильтр не применён.*department.*Сотрудники/);
  assert.deepEqual(unfiltered.data.rows, monthly.data.rows);
  assert.equal(filterChart(monthly, 'department', '  '), monthly);
  const empty = filterChart(monthly, 'month', 'нет');
  assert.deepEqual(empty.data.rows, []);
  assert.equal(empty.chartSpec.subtitle, 'Сотрудники');
});

test('WorkbookFollowsChartOrderAndFilters', () => {
  const charts = [chart('department'), chart('month')].map((item) => filterChart(item, 'department', 'Б'));
  const sheets = reportSheets(orderCharts(charts, ['month', 'department']), 'department', ['count']);
  assert.equal(sheets.length, 2);
  assert.deepEqual(sheets[0].columns, ['month', 'count']);
  assert.deepEqual(sheets[0].rows, [['А', 10], ['Б', 20]]);
  assert.match(sheets[0].subtitle ?? '', /Фильтр не применён/);
  assert.deepEqual(sheets[1].columns, ['count']);
  assert.deepEqual(sheets[1].rows, [[20]]);
  assert.deepEqual(reportSheets([filterChart(chart('month'), 'month', 'нет')], undefined, [])[0].columns, ['month', 'count']);
});

test('JoinMonthlySeriesByCategoryIncludingUnmatchedMonths', () => {
  const hires = chart('month');
  const exits = { ...chart('month'), data: { truncated: false, rows: [
    { month: 'Б', exits: 2 }, { month: 'В', exits: 3 },
  ] } };
  const table = reportTable(null, [hires, exits]);
  assert.deepEqual(table.columns, ['month', 'count', 'exits']);
  assert.deepEqual(table.rows, [{ month: 'А', count: 10 }, { month: 'Б', count: 20, exits: 2 }, { month: 'В', exits: 3 }]);
  assert.deepEqual(reportSheets([hires], hires.id, table.columns)[0].columns, ['month', 'count']);
  exits.data.rows[1].month = 'Б';
  assert.equal(reportTable(null, [hires, exits]).rows.length, 4);
  assert.equal(reportTable(null, [hires, chart('department')]).columns[0], 'Источник');
});

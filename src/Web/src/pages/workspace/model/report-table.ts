import type { AnalyticsChart } from '@/entities/analytics';
import type { Report } from '@/entities/report';
import type { ChartRow } from '@/shared/ui/charts';

const labels = new Map(Object.entries({
  division: 'Дивизион', department: 'Отдел', shop: 'Цех', unit: 'Участок', grade: 'Грейд',
  headcount: 'Численность', report_date: 'Дата отчёта', month: 'Месяц', year: 'Год', gender: 'Пол',
  hire_count: 'Принято', termination_count: 'Уволено', share_pct: 'Доля, %', quantity: 'Количество',
  category: 'Категория', organization: 'Организация', position: 'Должность', vacancy_count: 'Вакансии',
}));

export function columnTitle(key: string) {
  return labels.get(key.toLowerCase()) ?? key;
}

type Source = { rows: ChartRow[]; columns: string[]; key: string; title: string };

function canJoin(sources: Source[], key: string) {
  const measures = new Set<string>();
  for (const source of sources) {
    if (source.key !== key || !source.columns.includes(key)) return false;
    const values = new Set<unknown>();
    for (const row of source.rows) {
      const value = row[key];
      if ((typeof value !== 'string' && typeof value !== 'number') || values.has(value)) return false;
      values.add(value);
    }
    for (const column of source.columns) {
      if (column === key) continue;
      if (measures.has(column)) return false;
      measures.add(column);
    }
  }
  return true;
}

export function reportTable(report: Report | null, charts: AnalyticsChart[]) {
  const snapshot = report?.currentSnapshot;
  const sources = charts.map(({ chartSpec, data }, index) => {
    const rows = index === 0 && snapshot ? snapshot.rows : data.rows;
    const columns = new Set(index === 0 ? snapshot?.columns : []);
    for (const row of rows) for (const key of Object.keys(row)) columns.add(key);
    if (!columns.size) {
      columns.add(chartSpec.categoryKey);
      for (const series of chartSpec.series) columns.add(series.dataKey);
    }
    return { rows, columns: [...columns], key: chartSpec.categoryKey, title: chartSpec.title };
  });
  const primary = sources[0];
  if (!primary) return { rows: snapshot?.rows ?? [], columns: snapshot?.columns ?? [] };
  if (sources.length === 1) return primary;

  const columns = [...new Set(sources.flatMap((source) => source.columns))];
  const key = primary.key;
  // Повторяющиеся категории и разные разрезы нельзя связывать по позиции строки.
  if (!canJoin(sources, key)) {
    let sourceKey = 'Источник';
    while (columns.includes(sourceKey)) sourceKey += ' отчёта';
    const rows = sources.flatMap(({ rows, title }) => rows.map((row) => ({ [sourceKey]: title, ...row })));
    return { rows, columns: [sourceKey, ...columns] };
  }
  const joined = new Map<unknown, ChartRow>();
  for (const source of sources) {
    for (const row of source.rows) joined.set(row[key], { ...joined.get(row[key]), ...row });
  }
  return { rows: [...joined.values()], columns };
}

export function savedColumns(report: Report) {
  const config = report.viewConfig;
  const snapshot = report.currentSnapshot;
  if (!config) return null;
  // Ранее в конфиг попадали только столбцы первого набора.
  if (!config.combinedTable && snapshot?.charts && snapshot.charts.length > 1
    && snapshot.columns.every((column, i) => config.visibleColumns[i] === column)
    && snapshot.columns.length === config.visibleColumns.length) return null;
  return config.visibleColumns;
}

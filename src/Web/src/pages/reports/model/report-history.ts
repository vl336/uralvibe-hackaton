export type ReportScope = 'owned' | 'shared';
export type ReportType = 'table' | 'chart';

export type ReportSummary = {
  id: string;
  scope: ReportScope;
  title: string;
  author: string;
  updated: string;
  type: ReportType;
  view: string;
  rows: number;
  demoHref?: string;
};

export type ReportFilters = {
  query: string;
  favorites: 'all' | 'only';
  period: 'all' | '7' | '30' | '90';
  type: 'all' | ReportType;
  author: string;
  sort: 'newest' | 'oldest' | 'title' | 'favorites';
};

export const defaultFilters: ReportFilters = {
  query: '',
  favorites: 'all',
  period: 'all',
  type: 'all',
  author: '',
  sort: 'newest',
};

const normalize = (text: string) => text.toLocaleLowerCase('ru').replaceAll('ё', 'е');
const plural = new Intl.PluralRules('ru');

export function getVisibleReports(
  reports: readonly ReportSummary[],
  scope: ReportScope,
  filters: ReportFilters,
  favorites: ReadonlySet<string>,
) {
  const search = normalize(filters.query.trim());
  const since = new Date();
  const through = new Date(since);
  if (filters.period !== 'all') since.setDate(since.getDate() - Number(filters.period) + 1);
  const localDate = (date: Date) => new Date(date.getTime() - date.getTimezoneOffset() * 60_000).toISOString().slice(0, 10);
  const minDate = filters.period === 'all' ? '' : localDate(since);
  const maxDate = filters.period === 'all' ? '' : localDate(through);
  const visible = reports.filter((report) =>
    report.scope === scope
    && (!search || normalize(report.title).includes(search))
    && (filters.favorites === 'all' || favorites.has(report.id))
    && (!minDate || (report.updated >= minDate && report.updated <= maxDate))
    && (filters.type === 'all' || report.type === filters.type)
    && (scope === 'owned' || !filters.author || report.author === filters.author),
  );

  return visible.sort((left, right) => {
    const newest = right.updated.localeCompare(left.updated);
    if (filters.sort === 'oldest') return -newest;
    if (filters.sort === 'title') return left.title.localeCompare(right.title, 'ru') || newest;
    if (filters.sort === 'favorites') return Number(favorites.has(right.id)) - Number(favorites.has(left.id)) || newest;
    return newest;
  });
}

export function formatReportCount(value: number, forms: readonly [one: string, few: string, many: string]) {
  const category = plural.select(value);
  return `${value} ${forms[category === 'one' ? 0 : category === 'few' ? 1 : 2]}`;
}

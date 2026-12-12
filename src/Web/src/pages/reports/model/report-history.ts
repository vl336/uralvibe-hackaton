export type ReportScope = 'owned' | 'shared';
export type ReportType = 'table' | 'chart';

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

const plural = new Intl.PluralRules('ru');

export function formatReportCount(value: number, forms: readonly [one: string, few: string, many: string]) {
  const category = plural.select(value);
  return `${value} ${forms[category === 'one' ? 0 : category === 'few' ? 1 : 2]}`;
}

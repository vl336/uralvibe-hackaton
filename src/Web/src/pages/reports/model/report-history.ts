import type { ListReportsParams } from '@/entities/report';

export type ReportScope = NonNullable<ListReportsParams['scope']>;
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

export function filtersForScope(filters: ReportFilters, scope: ReportScope): ReportFilters {
  if (scope === 'owned') return { ...filters, author: '' };
  if (scope === 'favorites') {
    return { ...filters, favorites: 'all', sort: filters.sort === 'favorites' ? 'newest' : filters.sort };
  }
  return filters;
}

export function hasReportFilters(filters: ReportFilters) {
  return Boolean(filters.query.trim() || filters.author || filters.favorites === 'only'
    || filters.period !== 'all' || filters.type !== 'all');
}

const plural = new Intl.PluralRules('ru');

export function formatReportCount(value: number, forms: readonly [one: string, few: string, many: string]) {
  const category = plural.select(value);
  return `${value} ${forms[category === 'one' ? 0 : category === 'few' ? 1 : 2]}`;
}

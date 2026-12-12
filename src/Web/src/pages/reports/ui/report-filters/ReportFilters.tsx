import { Button } from '@/shared/ui/button/Button';
import { TextField } from '@/shared/ui/text-field/TextField';
import { defaultFilters, type ReportFilters as FilterValues, type ReportScope } from '../../model/report-history';
import { ReportFilter } from '../report-filter/ReportFilter';
import styles from './ReportFilters.module.css';

const favorites = [
  { value: 'all', label: 'Все отчёты' },
  { value: 'only', label: 'Только избранные' },
] as const;
const periods = [
  { value: 'all', label: 'За всё время' },
  { value: '7', label: 'За 7 дней' },
  { value: '30', label: 'За 30 дней' },
  { value: '90', label: 'За 90 дней' },
] as const;
const types = [
  { value: 'all', label: 'Все типы' },
  { value: 'table', label: 'Таблица' },
  { value: 'chart', label: 'График' },
] as const;
const sorts = [
  { value: 'newest', label: 'Сначала новые' },
  { value: 'oldest', label: 'Сначала старые' },
  { value: 'title', label: 'По названию' },
  { value: 'favorites', label: 'Сначала избранные' },
] as const;

type Props = {
  scope: ReportScope;
  filters: FilterValues;
  authors: readonly string[];
  onChange: (filters: FilterValues) => void;
};

export function ReportFilters({ scope, filters, authors, onChange }: Props) {
  const allAuthors =
    scope === 'shared' && filters.author && !authors.includes(filters.author)
      ? [filters.author, ...authors]
      : authors;
  const authorOptions = [
    { value: '', label: 'Все авторы' },
    ...allAuthors.map((author) => ({ value: author, label: author })),
  ];
  const hasChanges = filters.query !== defaultFilters.query
    || filters.favorites !== defaultFilters.favorites
    || filters.period !== defaultFilters.period
    || filters.type !== defaultFilters.type
    || filters.sort !== defaultFilters.sort
    || (scope === 'shared' && filters.author !== defaultFilters.author);

  return (
    <div className={styles.filters}>
      <div className={styles.controls} data-scope={scope} role="group" aria-label="Фильтры отчётов">
        <TextField
          compact type="search" maxLength={200} label="Поиск отчётов" placeholder="Поиск отчётов"
          value={filters.query} onChange={(event) => onChange({ ...filters, query: event.target.value })}
        />
        <ReportFilter label="Избранное" value={filters.favorites} options={favorites}
          onChange={(value) => onChange({ ...filters, favorites: value })} />
        <ReportFilter label="Период" value={filters.period} options={periods}
          onChange={(value) => onChange({ ...filters, period: value })} />
        <ReportFilter label="Тип отчёта" value={filters.type} options={types}
          onChange={(value) => onChange({ ...filters, type: value })} />
        {scope === 'shared' && (
          <ReportFilter label="Автор" value={filters.author} options={authorOptions}
            onChange={(value) => onChange({ ...filters, author: value })} />
        )}
        <ReportFilter label="Сортировка" value={filters.sort} options={sorts}
          onChange={(value) => onChange({ ...filters, sort: value })} />
      </div>
      {hasChanges && (
        <Button size="compact" variant="secondary" className={styles.reset} onClick={() => onChange(defaultFilters)}>
          Сбросить фильтры
        </Button>
      )}
    </div>
  );
}

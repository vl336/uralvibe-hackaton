import { columnTitle } from '../../model/report-table';
import { useEffect, useState } from 'react';
import { Button } from '@/shared/ui/button/Button';
import { Checkbox } from '@/shared/ui/checkbox/Checkbox';
import { Select } from '@/shared/ui/select/Select';
import { TextField } from '@/shared/ui/text-field/TextField';
import styles from './ReportParameters.module.css';

type Props = {
  allColumns: readonly string[];
  visibleColumns: readonly string[];
  filterColumn: string;
  filterValue: string;
  resetKey?: number;
  onFilter: (column: string, value: string) => void;
  onColumns: (columns: string[]) => void;
};

export function ReportParameters({
  allColumns,
  visibleColumns,
  filterColumn,
  filterValue,
  resetKey,
  onFilter,
  onColumns,
}: Props) {
  const [selectedColumn, setSelectedColumn] = useState(filterColumn);
  const [searchText, setSearchText] = useState(filterValue);

  useEffect(() => {
    setSelectedColumn(filterColumn);
    setSearchText(filterValue);
  }, [filterColumn, filterValue, resetKey]);

  return (
    <aside className={styles.parameters} id="report-parameters" aria-label="Параметры отчёта">
      <form
        className={`${styles.card} ${styles.conditions}`}
        onSubmit={(event) => {
          event.preventDefault();
          onFilter(selectedColumn, searchText);
        }}
      >
        <header>
          <h2>Условия</h2>
          <button
            type="button"
            onClick={() => {
              setSelectedColumn('');
              setSearchText('');
              onFilter('', '');
            }}
          >
            Сбросить
          </button>
        </header>
        <Select
          label="Столбец для фильтра"
          value={selectedColumn}
          onChange={(event) => setSelectedColumn(event.target.value)}
          disabled={allColumns.length === 0}
        >
          <option value="">Без фильтра</option>
          {allColumns.map((column) => (
            <option key={column} value={column}>{columnTitle(column)}</option>
          ))}
        </Select>
        <TextField
          label="Значение содержит"
          value={searchText}
          onChange={(event) => setSearchText(event.target.value)}
          placeholder="Введите значение…"
          disabled={!selectedColumn}
        />
        <Button type="submit" size="compact" fullWidth disabled={allColumns.length === 0}>
          Применить
        </Button>
      </form>

      <section className={`${styles.card} ${styles.columns}`} aria-labelledby="report-columns-heading">
        <header>
          <h2 id="report-columns-heading">Столбцы</h2>
          <button type="button" onClick={() => onColumns([...allColumns])} disabled={allColumns.length === 0}>
            Все
          </button>
        </header>
        <p>Поля из результата SELECT</p>
        <div className={styles.options}>
          {allColumns.length === 0 ? (
            <small>Столбцы появятся после выполнения запроса.</small>
          ) : (
            allColumns.map((column) => (
              <Checkbox
                key={column}
                checked={visibleColumns.includes(column)}
                onChange={(event) =>
                  onColumns(
                    event.target.checked
                      ? allColumns.filter((item) => item === column || visibleColumns.includes(item))
                      : visibleColumns.filter((item) => item !== column),
                  )
                }
              >
                {columnTitle(column)}
              </Checkbox>
            ))
          )}
        </div>
        <p>Скрытие столбцов не меняет данные и SQL-запрос.</p>
      </section>
    </aside>
  );
}

import { columnTitle } from '../../model/report-table';
import { useEffect, useState } from 'react';
import type { ChartRow } from '@/shared/ui/charts';
import check from '../../assets/check.svg';
import styles from './ResultTable.module.css';

const numberFormatter = new Intl.NumberFormat('ru-RU');

function formatCell(value: unknown): string {
  if (value == null) return '—';
  if (typeof value === 'number') {
    return Number.isFinite(value) ? numberFormatter.format(value) : '—';
  }
  if (typeof value === 'boolean') {
    return value ? 'Да' : 'Нет';
  }
  return String(value);
}

function isNumericColumn(rows: readonly ChartRow[], column: string): boolean {
  let sawValue = false;
  for (const row of rows) {
    const value = row[column];
    if (value == null) continue;
    sawValue = true;
    if (typeof value !== 'number') {
      return false;
    }
  }
  return sawValue;
}

function compareValues(left: unknown, right: unknown, ascending: boolean): number {
  if (left == null && right == null) return 0;
  if (left == null) return 1;
  if (right == null) return -1;

  let diff: number;
  if (typeof left === 'number' && typeof right === 'number') {
    diff = left - right;
  } else {
    diff = String(left).localeCompare(String(right), 'ru-RU', { numeric: true });
  }
  return ascending ? diff : -diff;
}

type Props = {
  rows: readonly ChartRow[];
  totalRowsCount: number;
  visibleColumns: readonly string[];
  truncated?: boolean;
};

export function ResultTable({ rows, totalRowsCount, visibleColumns, truncated = false }: Props) {
  const [sortColumn, setSortColumn] = useState<string | null>(null);
  const [ascending, setAscending] = useState(false);

  useEffect(() => {
    if (sortColumn && !visibleColumns.includes(sortColumn)) {
      setSortColumn(null);
    }
  }, [sortColumn, visibleColumns]);

  if (visibleColumns.length === 0 || rows.length === 0) {
    return (
      <div className={styles.viewport} role="region" aria-label="Таблица результата" tabIndex={0}>
        <p style={{ padding: '24px', margin: 0, color: 'var(--text-secondary)' }}>
          {totalRowsCount === 0
            ? 'Задайте вопрос в чате, чтобы получить табличный результат.'
            : 'Нет строк, подходящих под выбранные условия.'}
        </p>
      </div>
    );
  }

  const sorted = sortColumn
    ? [...rows].sort((a, b) => compareValues(a[sortColumn], b[sortColumn], ascending))
    : rows;

  function toggleSort(column: string) {
    if (sortColumn === column) {
      setAscending((prev) => !prev);
    } else {
      setSortColumn(column);
      setAscending(false);
    }
  }

  return (
    <div className={styles.viewport} role="region" aria-label="Таблица результата" tabIndex={0}>
      <table className={styles.table}>
        <thead>
          <tr>
            <th scope="col" className={styles.index}>№</th>
            {visibleColumns.map((column) => {
              const numeric = isNumericColumn(rows, column);
              const isSorted = sortColumn === column;
              return (
                <th
                  scope="col"
                  key={column}
                  className={numeric ? styles.numeric : styles.name}
                  aria-sort={isSorted ? (ascending ? 'ascending' : 'descending') : undefined}
                >
                  <button type="button" onClick={() => toggleSort(column)}>
                    {columnTitle(column)} {isSorted && <span aria-hidden="true">{ascending ? '↑' : '↓'}</span>}
                  </button>
                </th>
              );
            })}
          </tr>
        </thead>
        <tbody>
          {sorted.map((row, index) => (
            <tr key={index}>
              <td className={styles.index}>{index + 1}</td>
              {visibleColumns.map((column) => {
                const value = row[column];
                const numeric = typeof value === 'number';
                return (
                  <td key={column} data-date={typeof value === 'string' && /^\d{4}-\d{2}-\d{2}$/.test(value)} className={numeric ? styles.numeric : styles.name}>
                    {formatCell(value)}
                  </td>
                );
              })}
            </tr>
          ))}
          <tr aria-hidden="true" className={styles.filler}><td colSpan={visibleColumns.length + 1} /></tr>
        </tbody>
        <tfoot>
          <tr>
            <th scope="row" colSpan={visibleColumns.length + 1}>
              <div className={styles.footer}>
                <span aria-hidden="true" className={styles.dash}>—</span>
                <span>Строки</span>
                <small>{rows.length} из {totalRowsCount} строк</small>
                {truncated && <small>Показана ограниченная выборка</small>}
                {!truncated && rows.length === totalRowsCount && (
                  <small><img alt="" src={check} />Полная выборка</small>
                )}
              </div>
            </th>
          </tr>
        </tfoot>
      </table>
    </div>
  );
}

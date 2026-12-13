import { useLayoutEffect, useMemo, useRef, useState } from 'react';
import { formatCell, type DashboardSource } from '@/entities/dashboard';
import { createCsv, downloadResultFile } from '@/features/export-result';
import styles from './WidgetTable.module.css';

const collator = new Intl.Collator('ru', { numeric: true, sensitivity: 'base' });
const rowHeight = 32;

export function WidgetTable({ source }: { source: DashboardSource }) {
  const viewport = useRef<HTMLDivElement>(null);
  const [size, setSize] = useState(5);
  const [index, setIndex] = useState(0);
  const [sort, setSort] = useState<{ key: string; asc: boolean }>();
  const columns = source.columns ?? Object.keys(source.rows?.[0] ?? {});
  const rows = useMemo(() => {
    const data = source.rows ?? [];
    if (!sort) return data;
    return [...data].sort((a, b) => {
      const left = a[sort.key];
      const right = b[sort.key];
      const order = typeof left === 'number' && typeof right === 'number'
        ? left - right : collator.compare(formatCell(left), formatCell(right));
      return sort.asc ? order : -order;
    });
  }, [source.rows, sort]);

  useLayoutEffect(() => {
    const box = viewport.current;
    if (!box) return;
    const measure = () => setSize(Math.max(1, Math.floor(box.clientHeight / rowHeight) - 1));
    const observer = new ResizeObserver(measure);
    observer.observe(box);
    if (box.firstElementChild) observer.observe(box.firstElementChild);
    measure();
    return () => observer.disconnect();
  }, []);

  const pages = Math.max(1, Math.ceil(rows.length / size));
  const page = Math.min(pages - 1, Math.floor(index / size));
  const start = page * size;

  function orderBy(key: string) {
    setIndex(0);
    setSort({ key, asc: key !== sort?.key || !sort.asc });
  }

  return (
    <div className={styles.root}>
      <div className={styles.viewport} ref={viewport}>
        <table aria-label={source.title}>
          <thead><tr>{columns.map(key => (
            <th key={key} aria-sort={sort?.key === key ? (sort.asc ? 'ascending' : 'descending') : 'none'}>
              <button onClick={() => orderBy(key)}>{key} {sort?.key === key ? (sort.asc ? '↑' : '↓') : '↕'}</button>
            </th>
          ))}</tr></thead>
          <tbody>{rows.slice(start, start + size).map((row, i) => (
            <tr key={start + i}>{columns.map(key => (
              <td key={key} title={formatCell(row[key])} data-number={typeof row[key] === 'number'}>{formatCell(row[key])}</td>
            ))}</tr>
          ))}</tbody>
        </table>
      </div>
      <footer>
        <span aria-live="polite">{rows.length ? `${start + 1}–${Math.min(start + size, rows.length)} из ${rows.length}` : 'Нет строк'}
          {source.truncated && ' · выборка ограничена'}</span>
        <button type="button" className={styles.csv} aria-label="Скачать все строки в CSV"
          title="Скачать все строки в CSV" disabled={!rows.length || !columns.length}
          onClick={() => downloadResultFile(createCsv(columns, rows), 'metron-table.csv')}>CSV</button>
        <div className={styles.pagination}>
          <button aria-label="Предыдущая страница" disabled={!page} onClick={() => setIndex(start - size)}>‹</button>
          {page + 1} / {pages}
          <button aria-label="Следующая страница" disabled={page === pages - 1} onClick={() => setIndex(start + size)}>›</button>
        </div>
      </footer>
    </div>
  );
}

import { useState } from 'react';
import check from '../../assets/check.svg';
import { columns, departments, formatCount, formatShare, type ColumnId, type Department } from '../../model/demo-report';
import styles from './ResultTable.module.css';

type Props = {
  rows: readonly Department[];
  visibleColumns: readonly ColumnId[];
};

export function ResultTable({ rows, visibleColumns }: Props) {
  const [ascending, setAscending] = useState(false);
  const fields = columns.filter(({ id }) => visibleColumns.includes(id));
  const sorted = [...rows].sort((left, right) => ascending
    ? left.headcount - right.headcount
    : right.headcount - left.headcount);
  const totals = rows.reduce((sum, row) => ({
    headcount: sum.headcount + row.headcount,
    share: sum.share + row.share,
  }), { headcount: 0, share: 0 });

  return (
    <div className={styles.viewport} role="region" aria-label="Таблица результата" tabIndex={0}>
      <table className={styles.table}>
        <thead>
          <tr>
            <th scope="col" className={styles.index}>№</th>
            {fields.map(({ id, heading }) => (
              <th
                scope="col"
                key={id}
                className={id === 'name' ? styles.name : styles.numeric}
                aria-sort={id === 'headcount' ? (ascending ? 'ascending' : 'descending') : undefined}
              >
                {id === 'headcount' ? (
                  <button type="button" onClick={() => setAscending((active) => !active)}>
                    {heading} <span aria-hidden="true">{ascending ? '↑' : '↓'}</span>
                  </button>
                ) : heading}
              </th>
            ))}
          </tr>
        </thead>
        <tbody>
          {sorted.map(({ name, headcount, share }, index) => {
            const values = { name, headcount: formatCount(headcount), share: formatShare(share) };
            return (
              <tr key={name}>
                <td className={styles.index}>{index + 1}</td>
                {fields.map(({ id }) => (
                  <td key={id} className={id === 'name' ? styles.name : styles.numeric}>{values[id]}</td>
                ))}
              </tr>
            );
          })}
          <tr aria-hidden="true" className={styles.filler}><td colSpan={fields.length + 1} /></tr>
        </tbody>
        <tfoot>
          <tr>
            <th scope="row" colSpan={fields.some(({ id }) => id === 'name') ? 2 : 1}>
              <div className={styles.footer}>
                <span aria-hidden="true" className={styles.dash}>—</span>
                <span>Всего</span>
                <small>{rows.length} из {departments.length} строк</small>
                {rows.length === departments.length && <small><img alt="" src={check} />Итоги сходятся</small>}
              </div>
            </th>
            {fields.filter(({ id }) => id !== 'name').map(({ id }) => (
              <td className={styles.numeric} key={id}>
                {id === 'headcount' ? formatCount(totals.headcount) : `${totals.share}%`}
              </td>
            ))}
          </tr>
        </tfoot>
      </table>
    </div>
  );
}

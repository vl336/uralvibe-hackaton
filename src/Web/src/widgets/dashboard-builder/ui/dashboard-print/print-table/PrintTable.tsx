import { formatCell, type DashboardSource, type DashboardWidget } from '@/entities/dashboard';
import { tableColumns } from '../../../lib/print-appendix';
import styles from './PrintTable.module.css';

type Props = { source: DashboardSource } & (
  | { preview: DashboardWidget; slice?: never }
  | { preview?: never; slice: { columns: string[]; offset: number; end: number } }
);

export function PrintTable({ source, preview, slice }: Props) {
  const rows = source.rows ?? [];
  const chart = source.kind === 'chart' ? source.chartSpec : null;
  const columns = tableColumns(source);
  if (!rows.length || !columns.length) return <p>Нет данных</p>;

  const labels = new Map(chart?.series.map((item) => [item.dataKey, item.label]));
  if (chart) labels.set(chart.categoryKey, 'Категория');
  const { offset, end, columns: group } = slice ?? {
    offset: 0, end: Math.max(0, preview.h * 3 - 3), columns: columns.slice(0, Math.ceil(preview.w * 2 / 3)),
  };
  const shown = rows.slice(offset, end);

  return (
    <div
      className={preview ? styles.preview : styles.full}
      data-preview-only={shown.length < rows.length || group.length < columns.length}
    >
      <table className={styles.table}>
        <thead>
          <tr>
            {!preview && <th className={styles.number}>№</th>}
            {group.map((name) => (
              <th key={name} data-numeric={typeof rows[0][name] === 'number'}>{labels.get(name) ?? name}</th>
            ))}
          </tr>
        </thead>
        <tbody>
          {shown.map((row, rowIndex) => (
            <tr key={rowIndex}>
              {!preview && <td className={styles.number}>{offset + rowIndex + 1}</td>}
              {group.map((name) => (
                <td key={name} data-numeric={typeof row[name] === 'number'}>{formatCell(row[name])}</td>
              ))}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

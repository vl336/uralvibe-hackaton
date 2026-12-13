import { formatCell, type DashboardSource, type DashboardWidget } from '@/entities/dashboard';
import { printColumnGroups } from '../../../lib/print-layout';
import styles from './PrintTable.module.css';

type Props = {
  source: DashboardSource;
  preview?: DashboardWidget;
};

export function PrintTable({ source, preview }: Props) {
  const rows = source.rows ?? [];
  const chart = source.kind === 'chart' ? source.chartSpec : null;
  const series = chart?.type === 'donut' ? chart.series.slice(0, 1) : chart?.series ?? [];
  const columns = chart
    ? [chart.categoryKey, ...series.map((item) => item.dataKey)]
    : source.columns?.length ? source.columns : Object.keys(rows[0] ?? {});
  if (!rows.length || !columns.length) return <p>Нет данных</p>;

  const labels = new Map(series.map((item) => [item.dataKey, item.label]));
  if (chart) labels.set(chart.categoryKey, 'Категория');
  const shown = preview ? rows.slice(0, Math.max(0, preview.h * 3 - 3)) : rows;
  const groups = preview ? [columns.slice(0, Math.ceil(preview.w * 2 / 3))] : printColumnGroups(columns);

  return (
    <div
      className={preview ? styles.preview : styles.full}
      data-preview-only={shown.length < rows.length || groups[0].length < columns.length}
    >
      {groups.map((group, index) => (
        <table key={index} className={styles.table}>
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
                {!preview && <td className={styles.number}>{rowIndex + 1}</td>}
                {group.map((name) => (
                  <td key={name} data-numeric={typeof row[name] === 'number'}>{formatCell(row[name])}</td>
                ))}
              </tr>
            ))}
          </tbody>
        </table>
      ))}
    </div>
  );
}

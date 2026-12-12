import {
  Area,
  AreaChart,
  Bar,
  BarChart,
  CartesianGrid,
  Cell,
  Legend,
  Line,
  LineChart,
  Pie,
  PieChart,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from 'recharts';
import type { ChartRow, ChartSpec } from '../model/chart-spec';
import styles from './ChartRenderer.module.css';

const SERIES_COLORS = [
  'var(--chart-series-01)',
  'var(--chart-series-02)',
  'var(--chart-series-03)',
  'var(--chart-series-04)',
  'var(--chart-series-05)',
  'var(--chart-series-06)',
  'var(--chart-series-07)',
  'var(--chart-series-08)',
] as const;

function getSeriesColor(index: number): string {
  return SERIES_COLORS[index % SERIES_COLORS.length];
}

function toChartNumber(value: unknown): number | null {
  if (typeof value === 'number' && Number.isFinite(value)) {
    return value;
  }
  if (typeof value === 'string' && value.trim() !== '') {
    const parsed = Number(value);
    if (Number.isFinite(parsed)) {
      return parsed;
    }
  }
  return null;
}

function normalizeRows(rows: readonly ChartRow[], spec: ChartSpec): Record<string, string | number | null>[] {
  return rows.map((row) => {
    const normalized: Record<string, string | number | null> = {
      [spec.categoryKey]: row[spec.categoryKey] == null ? '—' : String(row[spec.categoryKey]),
    };
    for (const s of spec.series) {
      normalized[s.dataKey] = toChartNumber(row[s.dataKey]);
    }
    return normalized;
  });
}

type Props = {
  spec: ChartSpec;
  rows: readonly ChartRow[];
  hideTitle?: boolean;
  donutSummary?: { value: string; caption: string; colors: readonly string[] };
};

export function ChartRenderer({ spec, rows, hideTitle = false, donutSummary }: Props) {
  if (rows.length === 0 || spec.series.length === 0) {
    return <p className={styles.empty}>Нет данных для построения графика.</p>;
  }

  const data = normalizeRows(rows, spec);
  const tooltipStyle = {
    backgroundColor: 'var(--chart-surface)',
    border: '1px solid var(--chart-border)',
    borderRadius: 'var(--chart-radius)',
    color: 'var(--chart-text)',
    fontSize: 'var(--chart-label-size)',
  };

  return (
    <div className={styles.root}>
      {!hideTitle && (spec.title || spec.subtitle) && (
        <header className={styles.header}>
          {spec.title && <h2 className={styles.title}>{spec.title}</h2>}
          {spec.subtitle && <p className={styles.subtitle}>{spec.subtitle}</p>}
        </header>
      )}
      <div className={styles.canvas} data-summary={donutSummary ? true : undefined}>
        <ResponsiveContainer width="100%" height="100%">
          {spec.type === 'bar' ? (
            spec.orientation === 'horizontal' ? (
              <BarChart data={data} layout="vertical" margin={{ top: 8, right: 20, left: 16, bottom: 8 }}>
                <CartesianGrid stroke="var(--chart-grid)" strokeDasharray="3 3" horizontal={false} />
                <XAxis type="number" tick={{ fill: 'var(--chart-muted)', fontSize: 12 }} />
                <YAxis
                  type="category"
                  dataKey={spec.categoryKey}
                  width={130}
                  tick={{ fill: 'var(--chart-text)', fontSize: 12 }}
                />
                <Tooltip contentStyle={tooltipStyle} />
                {spec.series.length > 1 && <Legend />}
                {spec.series.map((s, index) => (
                  <Bar
                    key={s.dataKey}
                    dataKey={s.dataKey}
                    name={s.unit ? `${s.label} (${s.unit})` : s.label}
                    fill={getSeriesColor(index)}
                    radius={[0, 3, 3, 0]}
                  />
                ))}
              </BarChart>
            ) : (
              <BarChart data={data} margin={{ top: 8, right: 20, left: 8, bottom: 8 }}>
                <CartesianGrid stroke="var(--chart-grid)" strokeDasharray="3 3" vertical={false} />
                <XAxis dataKey={spec.categoryKey} tick={{ fill: 'var(--chart-muted)', fontSize: 12 }} />
                <YAxis tick={{ fill: 'var(--chart-muted)', fontSize: 12 }} />
                <Tooltip contentStyle={tooltipStyle} />
                {spec.series.length > 1 && <Legend />}
                {spec.series.map((s, index) => (
                  <Bar
                    key={s.dataKey}
                    dataKey={s.dataKey}
                    name={s.unit ? `${s.label} (${s.unit})` : s.label}
                    fill={getSeriesColor(index)}
                    radius={[3, 3, 0, 0]}
                  />
                ))}
              </BarChart>
            )
          ) : spec.type === 'line' ? (
            <LineChart data={data} margin={{ top: 8, right: 20, left: 8, bottom: 8 }}>
              <CartesianGrid stroke="var(--chart-grid)" strokeDasharray="3 3" vertical={false} />
              <XAxis dataKey={spec.categoryKey} tick={{ fill: 'var(--chart-muted)', fontSize: 12 }} />
              <YAxis tick={{ fill: 'var(--chart-muted)', fontSize: 12 }} />
              <Tooltip contentStyle={tooltipStyle} />
              {spec.series.length > 1 && <Legend />}
              {spec.series.map((s, index) => (
                <Line
                  key={s.dataKey}
                  type="monotone"
                  dataKey={s.dataKey}
                  name={s.unit ? `${s.label} (${s.unit})` : s.label}
                  stroke={getSeriesColor(index)}
                  strokeWidth={2.5}
                  dot={{ r: 3 }}
                />
              ))}
            </LineChart>
          ) : spec.type === 'area' ? (
            <AreaChart data={data} margin={{ top: 8, right: 20, left: 8, bottom: 8 }}>
              <CartesianGrid stroke="var(--chart-grid)" strokeDasharray="3 3" vertical={false} />
              <XAxis dataKey={spec.categoryKey} tick={{ fill: 'var(--chart-muted)', fontSize: 12 }} />
              <YAxis tick={{ fill: 'var(--chart-muted)', fontSize: 12 }} />
              <Tooltip contentStyle={tooltipStyle} />
              {spec.series.length > 1 && <Legend />}
              {spec.series.map((s, index) => (
                <Area
                  key={s.dataKey}
                  type="monotone"
                  dataKey={s.dataKey}
                  name={s.unit ? `${s.label} (${s.unit})` : s.label}
                  stroke={getSeriesColor(index)}
                  fill={getSeriesColor(index)}
                  fillOpacity={0.16}
                  strokeWidth={2.5}
                />
              ))}
            </AreaChart>
          ) : (
            <PieChart>
              <Tooltip contentStyle={tooltipStyle} />
              {!donutSummary && <Legend />}
              <Pie
                data={data}
                dataKey={spec.series[0].dataKey}
                nameKey={spec.categoryKey}
                cx="50%"
                cy="50%"
                innerRadius={donutSummary ? '67%' : '52%'}
                outerRadius={donutSummary ? '95%' : '80%'}
                paddingAngle={2}
                isAnimationActive={donutSummary ? false : 'auto'}
                stroke={donutSummary ? 'var(--chart-surface)' : undefined}
              >
                {data.map((_, index) => (
                  <Cell key={`cell-${index}`} fill={donutSummary?.colors[index] ?? getSeriesColor(index)} />
                ))}
              </Pie>
            </PieChart>
          )}
        </ResponsiveContainer>
        {donutSummary && (
          <div className={styles.summary}>
            <strong>{donutSummary.value}</strong>
            <span>{donutSummary.caption}</span>
          </div>
        )}
      </div>
    </div>
  );
}

import { useEffect, useRef, useState } from 'react';
import {
  Area,
  AreaChart,
  Bar,
  BarChart,
  CartesianGrid,
  Line,
  LineChart,
  ReferenceLine,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from 'recharts';
import { ChartLegend } from '../chart-legend/ChartLegend';
import { ChartTooltip } from '../chart-tooltip/ChartTooltip';
import {
  computeHorizontalBarHeight,
  computeNumericDomain,
  computeYAxisWidth,
  DISPLAY_CATEGORY_KEY,
  formatAxisTick,
  formatCategoryTick,
  getSeriesColor,
  INTERNAL_CATEGORY_KEY,
  type NormalizedCartesianRow,
} from '../model/chart-adaptation';
import type { ChartSeries } from '../model/chart-spec';
import styles from './CartesianChart.module.css';

type Props = {
  kind: 'bar' | 'line' | 'area';
  horizontal?: boolean;
  data: readonly NormalizedCartesianRow[];
  series: readonly ChartSeries[];
  labelMap: ReadonlyMap<string, string>;
  hasNegative: boolean;
  hasPositive: boolean;
  prefersReducedMotion: boolean;
};

const DASH_PATTERNS = [undefined, '5 4', '2 3', '8 3 2 3'] as const;

function getDashPattern(index: number): string | undefined {
  return DASH_PATTERNS[index % DASH_PATTERNS.length];
}

export function CartesianChart({
  kind,
  horizontal = false,
  data,
  series,
  labelMap,
  hasNegative,
  hasPositive,
  prefersReducedMotion,
}: Props) {
  const containerRef = useRef<HTMLDivElement | null>(null);
  const [isCompact, setIsCompact] = useState(false);

  useEffect(() => {
    const el = containerRef.current;
    if (!el || typeof ResizeObserver === 'undefined') {
      return;
    }
    const update = (width: number) => {
      setIsCompact(width > 0 && width < 480);
    };
    update(el.getBoundingClientRect().width);
    const observer = new ResizeObserver((entries) => {
      for (const entry of entries) {
        update(entry.contentRect.width);
      }
    });
    observer.observe(el);
    return () => observer.disconnect();
  }, []);

  const numericDomain = computeNumericDomain(data, series, kind);
  const categoryLabels = data.map((row) => row[DISPLAY_CATEGORY_KEY]);
  const horizontalYAxisWidth = computeYAxisWidth(categoryLabels, isCompact);
  const verticalYAxisWidth = isCompact ? 52 : 64;
  const maxLabelChars = isCompact ? 13 : 18;
  const animationDuration = prefersReducedMotion ? 0 : 240;
  const isAnimationActive = !prefersReducedMotion;
  const showDots = data.length <= 20;
  const dotRadius = data.length === 1 ? 4 : 3;
  const mutableData = data as NormalizedCartesianRow[];

  const formatCategory = (value: string | number) => {
    const raw = labelMap.get(String(value)) ?? String(value);
    return formatCategoryTick(raw, maxLabelChars);
  };

  const tooltipContent = (
    <ChartTooltip series={series} labelMap={labelMap} />
  );

  if (kind === 'bar' && horizontal) {
    const dynamicHeight = computeHorizontalBarHeight(data.length);
    return (
      <div ref={containerRef} className={styles.wrapper}>
        <div className={styles.scrollCanvas}>
          <ResponsiveContainer width="100%" height={dynamicHeight}>
            <BarChart
              data={mutableData}
              layout="vertical"
              margin={{ top: 8, right: 16, left: 4, bottom: 8 }}
            >
              <CartesianGrid stroke="var(--chart-grid)" strokeDasharray="3 5" horizontal={false} />
              <XAxis
                type="number"
                domain={numericDomain}
                tickFormatter={formatAxisTick}
                axisLine={false}
                tickLine={false}
                tickMargin={8}
                tick={{ fill: 'var(--chart-muted)', fontSize: 12 }}
              />
              <YAxis
                type="category"
                dataKey={INTERNAL_CATEGORY_KEY}
                width={horizontalYAxisWidth}
                tickFormatter={formatCategory}
                interval={0}
                axisLine={false}
                tickLine={false}
                tickMargin={8}
                tick={{ fill: 'var(--chart-text)', fontSize: 12 }}
              />
              {hasNegative && hasPositive && (
                <ReferenceLine x={0} stroke="var(--chart-border)" />
              )}
              <Tooltip content={tooltipContent} />
              {series.map((s, index) => (
                <Bar
                  key={s.dataKey}
                  dataKey={s.dataKey}
                  name={s.label}
                  fill={getSeriesColor(index)}
                  maxBarSize={32}
                  radius={hasNegative ? 0 : [0, 3, 3, 0]}
                  isAnimationActive={isAnimationActive}
                  animationDuration={animationDuration}
                />
              ))}
            </BarChart>
          </ResponsiveContainer>
        </div>
        {series.length > 1 && <ChartLegend variant="series" series={series} />}
      </div>
    );
  }

  return (
    <div ref={containerRef} className={styles.wrapper}>
      <div className={styles.canvas}>
        <ResponsiveContainer width="100%" height="100%">
          {kind === 'bar' ? (
            <BarChart data={mutableData} margin={{ top: 8, right: 16, left: 4, bottom: 8 }}>
              <CartesianGrid stroke="var(--chart-grid)" strokeDasharray="3 5" vertical={false} />
              <XAxis
                dataKey={INTERNAL_CATEGORY_KEY}
                tickFormatter={formatCategory}
                interval="preserveStartEnd"
                minTickGap={20}
                axisLine={false}
                tickLine={false}
                tickMargin={8}
                tick={{ fill: 'var(--chart-muted)', fontSize: 12 }}
              />
              <YAxis
                domain={numericDomain}
                width={verticalYAxisWidth}
                tickFormatter={formatAxisTick}
                axisLine={false}
                tickLine={false}
                tickMargin={8}
                tick={{ fill: 'var(--chart-muted)', fontSize: 12 }}
              />
              {hasNegative && hasPositive && (
                <ReferenceLine y={0} stroke="var(--chart-border)" />
              )}
              <Tooltip content={tooltipContent} />
              {series.map((s, index) => (
                <Bar
                  key={s.dataKey}
                  dataKey={s.dataKey}
                  name={s.label}
                  fill={getSeriesColor(index)}
                  maxBarSize={32}
                  radius={hasNegative ? 0 : [3, 3, 0, 0]}
                  isAnimationActive={isAnimationActive}
                  animationDuration={animationDuration}
                />
              ))}
            </BarChart>
          ) : kind === 'line' ? (
            <LineChart data={mutableData} margin={{ top: 8, right: 16, left: 4, bottom: 8 }}>
              <CartesianGrid stroke="var(--chart-grid)" strokeDasharray="3 5" vertical={false} />
              <XAxis
                dataKey={INTERNAL_CATEGORY_KEY}
                tickFormatter={formatCategory}
                interval="preserveStartEnd"
                minTickGap={28}
                axisLine={false}
                tickLine={false}
                tickMargin={8}
                tick={{ fill: 'var(--chart-muted)', fontSize: 12 }}
              />
              <YAxis
                domain={numericDomain}
                width={verticalYAxisWidth}
                tickFormatter={formatAxisTick}
                axisLine={false}
                tickLine={false}
                tickMargin={8}
                tick={{ fill: 'var(--chart-muted)', fontSize: 12 }}
              />
              <Tooltip content={tooltipContent} />
              {series.map((s, index) => (
                <Line
                  key={s.dataKey}
                  type="linear"
                  dataKey={s.dataKey}
                  name={s.label}
                  stroke={getSeriesColor(index)}
                  strokeWidth={2.5}
                  strokeDasharray={getDashPattern(index)}
                  connectNulls={false}
                  dot={showDots ? { r: dotRadius } : false}
                  activeDot={{ r: 4 }}
                  isAnimationActive={isAnimationActive}
                  animationDuration={animationDuration}
                />
              ))}
            </LineChart>
          ) : (
            <AreaChart data={mutableData} margin={{ top: 8, right: 16, left: 4, bottom: 8 }}>
              <CartesianGrid stroke="var(--chart-grid)" strokeDasharray="3 5" vertical={false} />
              <XAxis
                dataKey={INTERNAL_CATEGORY_KEY}
                tickFormatter={formatCategory}
                interval="preserveStartEnd"
                minTickGap={28}
                axisLine={false}
                tickLine={false}
                tickMargin={8}
                tick={{ fill: 'var(--chart-muted)', fontSize: 12 }}
              />
              <YAxis
                domain={numericDomain}
                width={verticalYAxisWidth}
                tickFormatter={formatAxisTick}
                axisLine={false}
                tickLine={false}
                tickMargin={8}
                tick={{ fill: 'var(--chart-muted)', fontSize: 12 }}
              />
              <Tooltip content={tooltipContent} />
              {series.map((s, index) => (
                <Area
                  key={s.dataKey}
                  type="linear"
                  dataKey={s.dataKey}
                  name={s.label}
                  stroke={getSeriesColor(index)}
                  fill={getSeriesColor(index)}
                  fillOpacity={0.16}
                  strokeWidth={2.5}
                  connectNulls={false}
                  dot={showDots ? { r: dotRadius } : false}
                  activeDot={{ r: 4 }}
                  isAnimationActive={isAnimationActive}
                  animationDuration={animationDuration}
                />
              ))}
            </AreaChart>
          )}
        </ResponsiveContainer>
      </div>
      {series.length > 1 && <ChartLegend variant="series" series={series} />}
    </div>
  );
}

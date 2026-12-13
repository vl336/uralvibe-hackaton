import { useEffect, useRef, useState } from 'react';
import {
  Area,
  AreaChart,
  Bar,
  BarChart,
  CartesianGrid,
  Cell,
  Line,
  LineChart,
  ReferenceLine,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from 'recharts';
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
  series: readonly (ChartSeries & { styleIndex: number })[];
  labelMap: ReadonlyMap<string, string>;
  hasNegative: boolean;
  hasPositive: boolean;
  prefersReducedMotion: boolean;
  categoryColors?: readonly string[];
};

const DASH_PATTERNS = [undefined, '5 4', '2 3', '8 3 2 3'] as const;

function getDashPattern(index: number): string | undefined {
  return DASH_PATTERNS[index % DASH_PATTERNS.length];
}

function isIsolatedPoint(
  data: readonly NormalizedCartesianRow[],
  dataKey: string,
  index: number,
): boolean {
  const current = data[index]?.[dataKey];
  if (typeof current !== 'number') {
    return false;
  }
  const prev = index > 0 ? data[index - 1]?.[dataKey] : null;
  const next = index < data.length - 1 ? data[index + 1]?.[dataKey] : null;
  return typeof prev !== 'number' && typeof next !== 'number';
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
  categoryColors,
}: Props) {
  const containerRef = useRef<HTMLDivElement | null>(null);
  const [width, setWidth] = useState(0);
  const isCompact = width > 0 && width < 480;

  useEffect(() => {
    const el = containerRef.current;
    if (!el || typeof ResizeObserver === 'undefined') {
      return;
    }
    setWidth(el.clientWidth);
    const observer = new ResizeObserver((entries) => {
      for (const entry of entries) setWidth(Math.floor(entry.contentRect.width));
    });
    observer.observe(el);
    return () => observer.disconnect();
  }, []);

  const numericDomain = computeNumericDomain(data, series, kind);
  const integerSeries = data.every((row) =>
    series.every(({ dataKey }) => row[dataKey] == null || Number.isInteger(row[dataKey])));
  const categoryLabels = data.map((row) => row[DISPLAY_CATEGORY_KEY]);
  const horizontalYAxisWidth = computeYAxisWidth(categoryLabels, isCompact);
  const verticalYAxisWidth = isCompact ? 52 : 64;
  const maxLabelChars = isCompact ? 13 : 18;
  const animationDuration = prefersReducedMotion ? 0 : 240;
  const isAnimationActive = !prefersReducedMotion;
  const showAllDots = data.length <= 20;
  const dotRadius = data.length === 1 ? 4 : 3;
  const chartData = [...data];

  const formatCategory = (value: string | number) => {
    const raw = labelMap.get(String(value)) ?? String(value);
    return formatCategoryTick(raw, maxLabelChars);
  };

  const tooltipContent = <ChartTooltip series={series} labelMap={labelMap} />;
  const tooltipWrapperStyle = { zIndex: 20, pointerEvents: 'none' as const };

  const renderLineDot = (dataKey: string, color: string) => {
    if (showAllDots) {
      return { r: dotRadius };
    }
    return (dotProps: { cx?: number; cy?: number; index?: number }) => {
      const idx = dotProps.index ?? -1;
      if (
        dotProps.cx == null ||
        dotProps.cy == null ||
        !isIsolatedPoint(data, dataKey, idx)
      ) {
        return <g key={`empty-dot-${idx}`} />;
      }
      return (
        <circle
          key={`isolated-dot-${idx}`}
          cx={dotProps.cx}
          cy={dotProps.cy}
          r={3}
          fill={color}
          stroke="var(--chart-surface)"
          strokeWidth={1.5}
        />
      );
    };
  };

  const barColors = categoryColors?.map((fill, index) => <Cell key={data[index][INTERNAL_CATEGORY_KEY]} fill={fill} />);

  if (kind === 'bar' && horizontal) {
    const dynamicHeight = Math.max(computeHorizontalBarHeight(data.length), data.length * 52 + 52);
    return (
      <div ref={containerRef} className={styles.wrapper}>
        <div className={styles.scrollCanvas}>
          <ResponsiveContainer width="100%" height={dynamicHeight}>
            <BarChart
              data={chartData}
              layout="vertical"
              margin={{ top: 8, right: 16, left: 4, bottom: 8 }}
            >
              <CartesianGrid stroke="var(--chart-grid)" strokeDasharray="3 5" horizontal={false} />
              <XAxis
                type="number"
                orientation="bottom"
                height={36}
                allowDecimals={!integerSeries}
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
                tickFormatter={(value) => labelMap.get(String(value)) ?? String(value)}
                interval={0}
                axisLine={false}
                tickLine={false}
                tickMargin={8}
                tick={{ fill: 'var(--chart-text)', fontSize: 12, width: horizontalYAxisWidth - 10, maxLines: 3 }}
              />
              {hasNegative && hasPositive && (
                <ReferenceLine x={0} stroke="var(--chart-border)" />
              )}
              <Tooltip
                content={tooltipContent}
                wrapperStyle={tooltipWrapperStyle}
                allowEscapeViewBox={{ x: false, y: false }}
              />
              {series.map((s) => (
                <Bar
                  key={s.dataKey}
                  dataKey={s.dataKey}
                  name={s.label}
                  fill={getSeriesColor(s.styleIndex)}
                  maxBarSize={32}
                  radius={hasNegative ? 0 : [0, 3, 3, 0]}
                  isAnimationActive={isAnimationActive}
                  animationDuration={animationDuration}
                >{barColors}</Bar>
              ))}
            </BarChart>
          </ResponsiveContainer>
        </div>
      </div>
    );
  }

  return (
    <div ref={containerRef} className={styles.wrapper}>
      <div className={styles.canvas}>
        <ResponsiveContainer width="100%" height="100%">
          {kind === 'bar' ? (
            <BarChart data={chartData} margin={{ top: 14, right: 20, left: 4, bottom: 8 }}>
              <CartesianGrid stroke="var(--chart-grid)" strokeDasharray="3 5" vertical={false} />
              <XAxis
                dataKey={INTERNAL_CATEGORY_KEY}
                tickFormatter={formatCategory}
                interval={!isCompact && data.length <= 12 ? 0 : 'preserveStartEnd'}
                minTickGap={data.length <= 12 ? 4 : 20}
                axisLine={false}
                tickLine={false}
                tickMargin={8}
                tick={{ fill: 'var(--chart-muted)', fontSize: 12 }}
              />
              <YAxis
                allowDecimals={!integerSeries}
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
              <Tooltip
                content={tooltipContent}
                wrapperStyle={tooltipWrapperStyle}
                allowEscapeViewBox={{ x: false, y: false }}
              />
              {series.map((s) => (
                <Bar
                  key={s.dataKey}
                  dataKey={s.dataKey}
                  name={s.label}
                  fill={getSeriesColor(s.styleIndex)}
                  maxBarSize={32}
                  radius={hasNegative ? 0 : [3, 3, 0, 0]}
                  isAnimationActive={isAnimationActive}
                  animationDuration={animationDuration}
                >{barColors}</Bar>
              ))}
            </BarChart>
          ) : kind === 'line' ? (
            <LineChart data={chartData} margin={{ top: 14, right: 28, left: 4, bottom: 8 }}>
              <CartesianGrid stroke="var(--chart-grid)" strokeDasharray="3 5" vertical={false} />
              <XAxis
                dataKey={INTERNAL_CATEGORY_KEY}
                tickFormatter={formatCategory}
                interval="preserveStartEnd"
                minTickGap={28}
                padding={{ left: 10, right: 14 }}
                axisLine={false}
                tickLine={false}
                tickMargin={8}
                tick={{ fill: 'var(--chart-muted)', fontSize: 12 }}
              />
              <YAxis
                allowDecimals={!integerSeries}
                domain={numericDomain}
                width={verticalYAxisWidth}
                tickFormatter={formatAxisTick}
                axisLine={false}
                tickLine={false}
                tickMargin={8}
                tick={{ fill: 'var(--chart-muted)', fontSize: 12 }}
              />
              <Tooltip
                content={tooltipContent}
                wrapperStyle={tooltipWrapperStyle}
                allowEscapeViewBox={{ x: false, y: false }}
              />
              {series.map((s) => {
                const color = getSeriesColor(s.styleIndex);
                return (
                  <Line
                    key={s.dataKey}
                    type="linear"
                    dataKey={s.dataKey}
                    name={s.label}
                    stroke={color}
                    strokeWidth={2.5}
                    strokeDasharray={getDashPattern(s.styleIndex)}
                    connectNulls={false}
                    dot={renderLineDot(s.dataKey, color)}
                    activeDot={{ r: 4 }}
                    isAnimationActive={isAnimationActive}
                    animationDuration={animationDuration}
                  />
                );
              })}
            </LineChart>
          ) : (
            <AreaChart data={chartData} margin={{ top: 14, right: 28, left: 4, bottom: 8 }}>
              <CartesianGrid stroke="var(--chart-grid)" strokeDasharray="3 5" vertical={false} />
              <XAxis
                dataKey={INTERNAL_CATEGORY_KEY}
                tickFormatter={formatCategory}
                interval="preserveStartEnd"
                minTickGap={28}
                padding={{ left: 10, right: 14 }}
                axisLine={false}
                tickLine={false}
                tickMargin={8}
                tick={{ fill: 'var(--chart-muted)', fontSize: 12 }}
              />
              <YAxis
                allowDecimals={!integerSeries}
                domain={numericDomain}
                width={verticalYAxisWidth}
                tickFormatter={formatAxisTick}
                axisLine={false}
                tickLine={false}
                tickMargin={8}
                tick={{ fill: 'var(--chart-muted)', fontSize: 12 }}
              />
              <Tooltip
                content={tooltipContent}
                wrapperStyle={tooltipWrapperStyle}
                allowEscapeViewBox={{ x: false, y: false }}
              />
              {series.map((s) => {
                const color = getSeriesColor(s.styleIndex);
                return (
                  <Area
                    key={s.dataKey}
                    type="linear"
                    dataKey={s.dataKey}
                    name={s.label}
                    stroke={color}
                    fill={color}
                    fillOpacity={0.16}
                    strokeWidth={2.5}
                    connectNulls={false}
                    dot={renderLineDot(s.dataKey, color)}
                    activeDot={{ r: 4 }}
                    isAnimationActive={isAnimationActive}
                    animationDuration={animationDuration}
                  />
                );
              })}
            </AreaChart>
          )}
        </ResponsiveContainer>
      </div>
    </div>
  );
}

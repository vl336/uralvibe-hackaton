import {
  getCategoryOrder,
  getSeriesColor,
  NEUTRAL_COLOR,
  toChartNumber,
} from './chart-format.ts';
import type { ChartRow, ChartSeries, ChartSpec } from './chart-spec';

export {
  formatAxisTick,
  formatCategoryTick,
  formatChartNumber,
  formatPercent,
  getSeriesColor,
  NEUTRAL_COLOR,
  parseDateTimestamp,
  SERIES_COLORS,
  toChartNumber,
  truncateLabel,
} from './chart-format.ts';

export const DONUT_TOP_N = 6;
export const DONUT_AUTO_BAR_THRESHOLD = 12;
export const VERTICAL_BAR_AUTO_HORIZONTAL_THRESHOLD = 12;

export const INTERNAL_CATEGORY_KEY = '__metronCategoryKey';
export const DISPLAY_CATEGORY_KEY = '__metronCategoryLabel';

export type NormalizedCartesianRow = Record<string, string | number | null> & {
  [INTERNAL_CATEGORY_KEY]: string;
  [DISPLAY_CATEGORY_KEY]: string;
};

export function visibleChartSeries(series: readonly ChartSeries[], isVisible: (key: string) => boolean) {
  return series
    .map((item, index) => ({ ...item, styleIndex: index }))
    .filter((item) => isVisible(item.dataKey));
}

export function hasNumericData(
  rows: readonly ChartRow[],
  series: readonly ChartSeries[],
): boolean {
  for (const row of rows) {
    for (const s of series) {
      if (toChartNumber(row[s.dataKey]) !== null) {
        return true;
      }
    }
  }
  return false;
}

export function prepareCartesianRows(
  rows: readonly ChartRow[],
  spec: ChartSpec,
  numericCategoryOrder = false,
): {
  data: NormalizedCartesianRow[];
  labelMap: ReadonlyMap<string, string>;
  hasNegative: boolean;
  hasPositive: boolean;
} {
  const rawItems = rows.map((row) => {
    const rawCat = row[spec.categoryKey];
    const displayLabel = rawCat == null || String(rawCat).trim() === '' ? '—' : String(rawCat);
    const values: Record<string, number | null> = {};
    for (const s of spec.series) {
      values[s.dataKey] = toChartNumber(row[s.dataKey]);
    }
    return { displayLabel, values };
  });

  if (spec.type === 'line' || spec.type === 'area') {
    const positions = getCategoryOrder(rawItems.map((item) => item.displayLabel), numericCategoryOrder);
    if (positions) {
      const indexed = rawItems.map((item, index) => ({ item, position: positions[index] }));
      indexed.sort((a, b) => a.position - b.position);
      rawItems.splice(0, rawItems.length, ...indexed.map((entry) => entry.item));
    }
  }

  const labelMap = new Map<string, string>();
  let hasNegative = false;
  let hasPositive = false;

  const data: NormalizedCartesianRow[] = rawItems.map(({ displayLabel, values }, index) => {
    let uniqueKey = displayLabel;
    if (labelMap.has(uniqueKey)) {
      let suffix = 2;
      while (labelMap.has(`${displayLabel}__${suffix}__${index}`)) {
        suffix += 1;
      }
      uniqueKey = `${displayLabel}__${suffix}__${index}`;
    }
    labelMap.set(uniqueKey, displayLabel);

    for (const s of spec.series) {
      const num = values[s.dataKey];
      if (num !== null) {
        if (num < 0) hasNegative = true;
        if (num > 0) hasPositive = true;
      }
    }

    return {
      ...values,
      [spec.categoryKey]: displayLabel,
      [INTERNAL_CATEGORY_KEY]: uniqueKey,
      [DISPLAY_CATEGORY_KEY]: displayLabel,
    };
  });

  return { data, labelMap, hasNegative, hasPositive };
}

export function prepareDonutBarRows(
  rows: readonly ChartRow[],
  spec: ChartSpec,
): {
  data: NormalizedCartesianRow[];
  labelMap: ReadonlyMap<string, string>;
  hasNegative: boolean;
  hasPositive: boolean;
} {
  const valueKey = spec.series[0]?.dataKey;
  if (!valueKey) {
    return { data: [], labelMap: new Map(), hasNegative: false, hasPositive: false };
  }

  const aggregated = new Map<string, number>();
  for (const row of rows) {
    const num = toChartNumber(row[valueKey]);
    if (num === null) {
      continue;
    }
    const rawCat = row[spec.categoryKey];
    const displayLabel = rawCat == null || String(rawCat).trim() === '' ? '—' : String(rawCat);
    aggregated.set(displayLabel, (aggregated.get(displayLabel) ?? 0) + num);
  }

  const entries = Array.from(aggregated.entries()).sort((a, b) => b[1] - a[1]);
  const labelMap = new Map<string, string>();
  let hasNegative = false;
  let hasPositive = false;

  const data: NormalizedCartesianRow[] = entries.map(([displayLabel, value]) => {
    labelMap.set(displayLabel, displayLabel);
    if (value < 0) hasNegative = true;
    if (value > 0) hasPositive = true;
    return {
      [valueKey]: value,
      [spec.categoryKey]: displayLabel,
      [INTERNAL_CATEGORY_KEY]: displayLabel,
      [DISPLAY_CATEGORY_KEY]: displayLabel,
    };
  });

  return { data, labelMap, hasNegative, hasPositive };
}

export function computeNumericDomain(
  data: readonly NormalizedCartesianRow[],
  series: readonly ChartSeries[],
  chartType: 'bar' | 'line' | 'area',
): [number | 'auto', number | 'auto'] {
  let min = Infinity;
  let max = -Infinity;
  let integer = true;

  for (const row of data) {
    for (const s of series) {
      const val = row[s.dataKey];
      if (typeof val === 'number' && Number.isFinite(val)) {
        if (!Number.isInteger(val)) integer = false;
        if (val < min) min = val;
        if (val > max) max = val;
      }
    }
  }

  if (!Number.isFinite(min) || !Number.isFinite(max)) {
    return [0, 1];
  }

  const padded = (lower: number, upper: number): [number, number] => integer
    ? [Math.floor(lower), Math.ceil(upper)]
    : [lower, upper];

  if (chartType === 'bar') {
    if (min >= 0) {
      return [0, 'auto'];
    }
    if (max <= 0) {
      return ['auto', 0];
    }
    const span = max - min;
    const pad = span * 0.08;
    return padded(min - pad, max + pad);
  }

  if (min === max) {
    if (min === 0) {
      return [0, 1];
    }
    const pad = Math.max(Math.abs(min) * 0.05, 1e-4);
    const lower = min > 0 ? Math.max(0, min - pad) : min - pad;
    return padded(lower, max + pad);
  }

  const span = max - min;
  const pad = span * 0.1;
  const lower = min >= 0 ? Math.max(0, min - pad) : min - pad;
  const upper = max <= 0 ? Math.min(0, max + pad) : max + pad;
  return padded(lower, upper);
}

export type DonutSlice = {
  id: string;
  name: string;
  value: number;
  share: number;
  color: string;
  isOther?: boolean;
};

export function visibleDonutData(slices: readonly DonutSlice[], isVisible: (id: string) => boolean) {
  const total = slices.reduce((sum, slice) => isVisible(slice.id) ? sum + slice.value : sum, 0);
  const legend = slices.map((slice) => ({
    ...slice,
    share: total > 0 && isVisible(slice.id) ? slice.value / total : 0,
  }));
  return { total, legend, visible: legend.filter((slice) => isVisible(slice.id)) };
}

export type DonutAdaptationResult =
  | {
      kind: 'pie';
      slices: DonutSlice[];
      total: number;
      groupedOtherCount: number;
      canSwitchToBar: boolean;
    }
  | {
      kind: 'bar-fallback';
      reason: 'negative-or-zero' | 'too-many-categories';
      canSwitchToPie: boolean;
    };

export function prepareDonutData(
  rows: readonly ChartRow[],
  spec: ChartSpec,
  options: {
    donutColors?: readonly string[];
    forcePie?: boolean;
    isSummary?: boolean;
  } = {},
): DonutAdaptationResult {
  const valueKey = spec.series[0]?.dataKey;
  if (!valueKey) {
    return { kind: 'bar-fallback', reason: 'negative-or-zero', canSwitchToPie: false };
  }

  const aggregated = new Map<string, { name: string; value: number; colorIndex: number }>();
  let hasNegative = false;

  rows.forEach((row, index) => {
    const num = toChartNumber(row[valueKey]);
    if (num === null) {
      return;
    }
    if (num < 0) {
      hasNegative = true;
    }
    const rawCat = row[spec.categoryKey];
    const name = rawCat == null || String(rawCat).trim() === '' ? '—' : String(rawCat);
    const existing = aggregated.get(name);
    if (existing) {
      existing.value += num;
    } else {
      aggregated.set(name, { name, value: num, colorIndex: index });
    }
  });

  if (hasNegative) {
    return { kind: 'bar-fallback', reason: 'negative-or-zero', canSwitchToPie: false };
  }

  // Preserve original color assignment BEFORE filtering out zero values
  const positiveEntries = Array.from(aggregated.values())
    .map((entry) => ({
      ...entry,
      color: options.donutColors?.[entry.colorIndex] ?? getSeriesColor(entry.colorIndex),
    }))
    .filter((entry) => entry.value > 0);

  const total = positiveEntries.reduce((sum, entry) => sum + entry.value, 0);
  if (total <= 0 || positiveEntries.length === 0) {
    return { kind: 'bar-fallback', reason: 'negative-or-zero', canSwitchToPie: false };
  }

  if (options.isSummary) {
    return {
      kind: 'pie',
      total,
      groupedOtherCount: 0,
      canSwitchToBar: false,
      slices: positiveEntries.map((entry) => ({
        id: `slice-${entry.name}`,
        name: entry.name,
        value: entry.value,
        share: entry.value / total,
        color: entry.color,
      })),
    };
  }

  if (positiveEntries.length > DONUT_AUTO_BAR_THRESHOLD && !options.forcePie) {
    return {
      kind: 'bar-fallback',
      reason: 'too-many-categories',
      canSwitchToPie: true,
    };
  }

  if (positiveEntries.length <= DONUT_TOP_N) {
    return {
      kind: 'pie',
      total,
      groupedOtherCount: 0,
      canSwitchToBar: positiveEntries.length > 3,
      slices: positiveEntries.map((entry) => ({
        id: `slice-${entry.name}`,
        name: entry.name,
        value: entry.value,
        share: entry.value / total,
        color: entry.color,
      })),
    };
  }

  const sorted = [...positiveEntries].sort((a, b) => b.value - a.value);
  const top = sorted.slice(0, DONUT_TOP_N);
  const rest = sorted.slice(DONUT_TOP_N);
  const restTotal = rest.reduce((sum, item) => sum + item.value, 0);

  const slices: DonutSlice[] = top.map((entry, idx) => ({
    id: `slice-${entry.name}`,
    name: entry.name,
    value: entry.value,
    share: entry.value / total,
    color: options.donutColors?.[entry.colorIndex] ?? getSeriesColor(idx),
  }));

  if (restTotal > 0) {
    slices.push({
      id: '__other__',
      name: 'Прочее',
      value: restTotal,
      share: restTotal / total,
      color: NEUTRAL_COLOR,
      isOther: true,
    });
  }

  return {
    kind: 'pie',
    total,
    groupedOtherCount: rest.length,
    canSwitchToBar: true,
    slices,
  };
}

export function shouldUseHorizontalBar(
  spec: ChartSpec,
  data: readonly NormalizedCartesianRow[],
): boolean {
  if (spec.orientation === 'horizontal') {
    return true;
  }
  if (data.length > VERTICAL_BAR_AUTO_HORIZONTAL_THRESHOLD) {
    return true;
  }
  const maxLabelLength = data.reduce(
    (max, row) => Math.max(max, row[DISPLAY_CATEGORY_KEY].length),
    0,
  );
  return data.length > 5 && maxLabelLength > 20;
}

export function computeHorizontalBarHeight(rowCount: number): number {
  return Math.max(240, rowCount * 32 + 48);
}

export function computeYAxisWidth(
  labels: readonly string[],
  isCompactContainer: boolean,
): number {
  const maxLen = labels.reduce((max, label) => Math.max(max, label.length), 0);
  const estimated = Math.min(maxLen, isCompactContainer ? 14 : 20) * 7 + 16;
  const minWidth = isCompactContainer ? 72 : 84;
  const maxWidth = isCompactContainer ? 112 : 156;
  return Math.max(minWidth, Math.min(maxWidth, estimated));
}

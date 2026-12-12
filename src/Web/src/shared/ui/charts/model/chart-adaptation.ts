import type { ChartRow, ChartSeries, ChartSpec } from './chart-spec';

export const SERIES_COLORS = [
  'var(--chart-series-01)',
  'var(--chart-series-02)',
  'var(--chart-series-03)',
  'var(--chart-series-04)',
  'var(--chart-series-05)',
  'var(--chart-series-06)',
  'var(--chart-series-07)',
  'var(--chart-series-08)',
] as const;

export const NEUTRAL_COLOR = 'var(--chart-neutral)';

export const DONUT_TOP_N = 6;
export const DONUT_AUTO_BAR_THRESHOLD = 12;
export const VERTICAL_BAR_AUTO_HORIZONTAL_THRESHOLD = 12;

export const INTERNAL_CATEGORY_KEY = '__metronCategoryKey';
export const DISPLAY_CATEGORY_KEY = '__metronCategoryLabel';

const numberFormatter = new Intl.NumberFormat('ru-RU', { maximumFractionDigits: 2 });
const compactFormatter = new Intl.NumberFormat('ru-RU', {
  notation: 'compact',
  maximumFractionDigits: 1,
});
const percentFormatter = new Intl.NumberFormat('ru-RU', {
  style: 'percent',
  maximumFractionDigits: 1,
});

export function getSeriesColor(index: number): string {
  return SERIES_COLORS[index % SERIES_COLORS.length];
}

export function toChartNumber(value: unknown): number | null {
  if (typeof value === 'number') {
    return Number.isFinite(value) ? value : null;
  }
  if (typeof value === 'string') {
    const trimmed = value.trim();
    if (trimmed === '') {
      return null;
    }
    const compact = trimmed.replace(/[\s\u00A0]+/g, '');
    const normalized =
      compact.includes(',') && !compact.includes('.')
        ? compact.replace(',', '.')
        : compact;
    const parsed = Number(normalized);
    return Number.isFinite(parsed) ? parsed : null;
  }
  return null;
}

export function formatChartNumber(value: number, unit?: string | null): string {
  const formatted = numberFormatter.format(value);
  return unit ? `${formatted} ${unit}` : formatted;
}

export function formatAxisTick(value: number): string {
  if (!Number.isFinite(value)) {
    return '';
  }
  if (Math.abs(value) >= 100_000) {
    return compactFormatter.format(value);
  }
  return numberFormatter.format(value);
}

export function formatPercent(share: number): string {
  return percentFormatter.format(Number.isFinite(share) ? share : 0);
}

export function truncateLabel(label: string, maxLength = 18): string {
  if (label.length <= maxLength) {
    return label;
  }
  return `${label.slice(0, Math.max(1, maxLength - 1)).trimEnd()}…`;
}

const ISO_DATE_ONLY_RE = /^(\d{4})-(\d{2})-(\d{2})$/;
const ISO_DATETIME_RE = /^(\d{4})-(\d{2})-(\d{2})T\d{2}:\d{2}/;
const YEAR_MONTH_RE = /^(\d{4})-(\d{2})$/;

export function parseDateTimestamp(raw: string): number | null {
  const trimmed = raw.trim();
  const ym = YEAR_MONTH_RE.exec(trimmed);
  if (ym) {
    const ts = Date.UTC(Number(ym[1]), Number(ym[2]) - 1, 1);
    return Number.isFinite(ts) ? ts : null;
  }
  if (ISO_DATE_ONLY_RE.test(trimmed) || ISO_DATETIME_RE.test(trimmed)) {
    const ts = Date.parse(trimmed);
    return Number.isFinite(ts) ? ts : null;
  }
  return null;
}

export function formatCategoryTick(label: string, maxLength = 18): string {
  const trimmed = label.trim();
  const ym = YEAR_MONTH_RE.exec(trimmed);
  if (ym) {
    return `${ym[2]}.${ym[1]}`;
  }
  const isoDate = ISO_DATE_ONLY_RE.exec(trimmed) ?? ISO_DATETIME_RE.exec(trimmed);
  if (isoDate) {
    return `${isoDate[3]}.${isoDate[2]}.${isoDate[1]}`;
  }
  return truncateLabel(label, maxLength);
}

export type NormalizedCartesianRow = Record<string, string | number | null> & {
  [INTERNAL_CATEGORY_KEY]: string;
  [DISPLAY_CATEGORY_KEY]: string;
};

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
    const timestamps = rawItems.map((item) => parseDateTimestamp(item.displayLabel));
    if (timestamps.length > 1 && timestamps.every((ts): ts is number => ts !== null)) {
      const indexed = rawItems.map((item, idx) => ({ item, ts: timestamps[idx] }));
      indexed.sort((a, b) => a.ts - b.ts);
      rawItems.splice(0, rawItems.length, ...indexed.map((entry) => entry.item));
    }
  }

  const labelCounts = new Map<string, number>();
  const labelMap = new Map<string, string>();
  let hasNegative = false;
  let hasPositive = false;

  const data: NormalizedCartesianRow[] = rawItems.map(({ displayLabel, values }) => {
    const seen = labelCounts.get(displayLabel) ?? 0;
    labelCounts.set(displayLabel, seen + 1);
    const uniqueKey = seen === 0 ? displayLabel : `${displayLabel}__${seen + 1}`;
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

export function computeNumericDomain(
  data: readonly NormalizedCartesianRow[],
  series: readonly ChartSeries[],
  chartType: 'bar' | 'line' | 'area',
): [number | 'auto', number | 'auto'] {
  let min = Infinity;
  let max = -Infinity;

  for (const row of data) {
    for (const s of series) {
      const val = row[s.dataKey];
      if (typeof val === 'number' && Number.isFinite(val)) {
        if (val < min) min = val;
        if (val > max) max = val;
      }
    }
  }

  if (!Number.isFinite(min) || !Number.isFinite(max)) {
    return [0, 1];
  }

  if (chartType === 'bar') {
    if (min >= 0) {
      return [0, 'auto'];
    }
    if (max <= 0) {
      return ['auto', 0];
    }
    const span = max - min;
    const pad = span * 0.08;
    return [min - pad, max + pad];
  }

  if (min === max) {
    if (min === 0) {
      return [0, 1];
    }
    const pad = Math.max(Math.abs(min) * 0.05, 1);
    const lower = min > 0 ? Math.max(0, min - pad) : min - pad;
    return [lower, max + pad];
  }

  const span = max - min;
  const pad = span * 0.1;
  const lower = min >= 0 ? Math.max(0, min - pad) : min - pad;
  const upper = max <= 0 ? Math.min(0, max + pad) : max + pad;
  return [lower, upper];
}

export type DonutSlice = {
  name: string;
  value: number;
  share: number;
  color: string;
  isOther?: boolean;
};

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

  // Aggregate duplicate categories while preserving first-seen order and original color index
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

  // Preserve original color assignment BEFORE filtering out zero values (critical for QualityBreakdown)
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
      slices: positiveEntries.map((entry, idx) => ({
        name: entry.name,
        value: entry.value,
        share: entry.value / total,
        color: options.donutColors?.[entry.colorIndex] ?? getSeriesColor(idx),
      })),
    };
  }

  const sorted = [...positiveEntries].sort((a, b) => b.value - a.value);
  const top = sorted.slice(0, DONUT_TOP_N);
  const rest = sorted.slice(DONUT_TOP_N);
  const restTotal = rest.reduce((sum, item) => sum + item.value, 0);

  const slices: DonutSlice[] = top.map((entry, idx) => ({
    name: entry.name,
    value: entry.value,
    share: entry.value / total,
    color: getSeriesColor(idx),
  }));

  if (restTotal > 0) {
    slices.push({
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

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

export function getCategoryOrder(labels: readonly string[], numeric: boolean): number[] | null {
  const positions = labels.map(numeric ? toChartNumber : parseDateTimestamp);
  return positions.length > 1 && positions.every((position) => position !== null) ? positions : null;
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
const ISO_DATETIME_RE = /^(\d{4})-(\d{2})-(\d{2})T(\d{2}):(\d{2})/;
const YEAR_MONTH_RE = /^(\d{4})-(\d{2})$/;

function isValidMonth(month: number): boolean {
  return month >= 1 && month <= 12;
}

function isValidDay(year: number, month: number, day: number): boolean {
  if (!isValidMonth(month) || day < 1 || day > 31) {
    return false;
  }
  const d = new Date(Date.UTC(year, month - 1, day));
  return d.getUTCFullYear() === year && d.getUTCMonth() === month - 1 && d.getUTCDate() === day;
}

export function parseDateTimestamp(raw: string): number | null {
  const trimmed = raw.trim();
  if (/^(?:19|20)\d{2}$/.test(trimmed)) return Date.UTC(Number(trimmed), 0, 1);
  const ym = YEAR_MONTH_RE.exec(trimmed);
  if (ym) {
    const year = Number(ym[1]);
    const month = Number(ym[2]);
    if (!isValidMonth(month)) {
      return null;
    }
    return Date.UTC(year, month - 1, 1);
  }

  const dateOnly = ISO_DATE_ONLY_RE.exec(trimmed);
  if (dateOnly) {
    const year = Number(dateOnly[1]);
    const month = Number(dateOnly[2]);
    const day = Number(dateOnly[3]);
    if (!isValidDay(year, month, day)) {
      return null;
    }
    return Date.UTC(year, month - 1, day);
  }

  const dateTime = ISO_DATETIME_RE.exec(trimmed);
  if (dateTime) {
    const year = Number(dateTime[1]);
    const month = Number(dateTime[2]);
    const day = Number(dateTime[3]);
    if (!isValidDay(year, month, day)) {
      return null;
    }
    const ts = Date.parse(trimmed);
    return Number.isFinite(ts) ? ts : null;
  }

  return null;
}

export function formatCategoryTick(label: string, maxLength = 18): string {
  const trimmed = label.trim();
  const ym = YEAR_MONTH_RE.exec(trimmed);
  if (ym && isValidMonth(Number(ym[2]))) {
    return `${ym[2]}.${ym[1]}`;
  }

  const dateOnly = ISO_DATE_ONLY_RE.exec(trimmed);
  if (dateOnly && isValidDay(Number(dateOnly[1]), Number(dateOnly[2]), Number(dateOnly[3]))) {
    return `${dateOnly[3]}.${dateOnly[2]}.${dateOnly[1]}`;
  }

  const dateTime = ISO_DATETIME_RE.exec(trimmed);
  if (dateTime && isValidDay(Number(dateTime[1]), Number(dateTime[2]), Number(dateTime[3]))) {
    const timePart =
      dateTime[4] === '00' && dateTime[5] === '00' ? '' : ` ${dateTime[4]}:${dateTime[5]}`;
    return `${dateTime[3]}.${dateTime[2]}.${dateTime[1]}${timePart}`;
  }

  return truncateLabel(label, maxLength);
}

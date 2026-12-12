const numbers = new Intl.NumberFormat('ru-RU');
const percentages = new Intl.NumberFormat('ru-RU', { style: 'percent', maximumFractionDigits: 1 });
const seconds = new Intl.NumberFormat('ru-RU', { maximumFractionDigits: 2 });
const date = new Intl.DateTimeFormat('ru-RU', {
  day: 'numeric', month: 'long', year: 'numeric', timeZone: 'UTC',
});
const time = new Intl.DateTimeFormat('ru-RU', { hour: '2-digit', minute: '2-digit', timeZone: 'UTC' });

export function formatCount(count: number) {
  return numbers.format(count);
}

export function formatRatio(value: number | null | undefined) {
  return value == null ? '—' : percentages.format(value);
}

export function formatDuration(milliseconds: number | null | undefined) {
  if (milliseconds == null) return '—';
  return milliseconds < 1000
    ? `${numbers.format(Math.round(milliseconds))} мс`
    : `${seconds.format(milliseconds / 1000)} с`;
}

export function formatRange(from: string, to: string) {
  const end = new Date(to);
  return `${date.formatRange(new Date(from), end)} · на ${time.format(end)} UTC`;
}

export function formatCost(cost: number | null | undefined, unit: string | null | undefined) {
  if (cost == null || !unit) return 'Нет данных';
  return `${cost.toLocaleString('ru-RU', { maximumFractionDigits: 6 })} ${unit}`;
}

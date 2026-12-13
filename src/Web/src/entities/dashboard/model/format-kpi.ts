// Сервер отдаёт число строкой. Не преобразуем его в Number, чтобы сохранить точность.
export function formatKpi(value: string | null | undefined): string {
  if (!value) return '—';
  const parts = /^(-?\d+)(?:[.,](\d+))?([eE][+-]?\d+)?$/.exec(value);
  if (!parts) return value;
  const [, whole, fraction, exponent] = parts;
  const grouped = whole.replace(/\B(?=(\d{3})+(?!\d))/g, '.');
  return grouped + (fraction ? ',' + fraction : '') + (exponent ?? '');
}

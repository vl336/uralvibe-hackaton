import type { PersonalUsage } from '../api/personal-usage';

const monthFormat = new Intl.DateTimeFormat('ru-RU', { month: 'short', timeZone: 'UTC' });
const dayFormat = new Intl.DateTimeFormat('ru-RU', { day: 'numeric', month: 'long', year: 'numeric', timeZone: 'UTC' });

export const activityNumber = new Intl.NumberFormat('ru-RU');

export function buildActivityCalendar({ from, through, days }: PersonalUsage) {
  const cursor = new Date(`${from}T00:00:00Z`);
  const end = new Date(`${through}T00:00:00Z`);
  const offset = (cursor.getUTCDay() + 6) % 7;
  const data = new Map(days.map((day) => [day.date, day]));
  const cells = [];
  const months: { week: number; label: string }[] = [];

  for (let slot = offset; cursor <= end; slot += 1, cursor.setUTCDate(cursor.getUTCDate() + 1)) {
    const key = cursor.toISOString().slice(0, 10);
    const week = Math.floor(slot / 7) + 1;
    const day = data.get(key);
    if (cursor.getUTCDate() === 1 || slot === offset) {
      const month = { week, label: monthFormat.format(cursor) };
      if (months.at(-1)?.week === week) months.pop();
      months.push(month);
    }
    cells.push({
      key, week, weekday: slot % 7, label: dayFormat.format(cursor),
      requests: day?.requests ?? 0, tokens: day?.tokens ?? 0,
    });
  }

  return { cells, months };
}

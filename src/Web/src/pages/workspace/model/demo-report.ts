export const reportTitle = 'Численность по подразделениям';

export const departments = [
  { name: 'Продукт', headcount: 360, share: 28 },
  { name: 'Разработка', headcount: 308, share: 24 },
  { name: 'Маркетинг', headcount: 180, share: 14 },
  { name: 'Операции', headcount: 154, share: 12 },
  { name: 'Продажи', headcount: 141, share: 11 },
  { name: 'Прочие', headcount: 141, share: 11 },
] as const;

export type Department = (typeof departments)[number];
export type Message = { role: 'user' | 'assistant'; text: string };

export const demoMessages: readonly Message[] = [
  { role: 'user', text: 'Покажи численность по подразделениям.' },
  { role: 'assistant', text: 'Подготовил запрос с группировкой по подразделениям.' },
  { role: 'user', text: 'Оставь только работающих сотрудников.' },
  { role: 'assistant', text: "Добавил условие status = 'active'. Сейчас в таблице 1 284 сотрудника в 6 подразделениях." },
];

export const reportSummary = 'В шести подразделениях работают 1 284 сотрудника. Больше всего сотрудников в подразделениях «Продукт» и «Разработка».';

export const reportSql = `SELECT department,
       COUNT(*) AS headcount,
       ROUND(100.0 * COUNT(*) / SUM(COUNT(*)) OVER (), 1) AS share
FROM employees
WHERE status = 'active'
GROUP BY department
ORDER BY headcount DESC;`;

export const columns = [
  { id: 'name', label: 'Подразделение', heading: 'Подразделение' },
  { id: 'headcount', label: 'Численность', heading: 'Сотрудники' },
  { id: 'share', label: 'Доля от общего числа', heading: 'Доля' },
] as const;

export type ColumnId = (typeof columns)[number]['id'];
export const allColumns = columns.map(({ id }) => id);
export const formatCount = new Intl.NumberFormat('ru-RU').format;
const shareNumber = new Intl.NumberFormat('ru-RU', {
  minimumFractionDigits: 1,
  maximumFractionDigits: 1,
});

export function formatShare(share: number) {
  return `${shareNumber.format(share)}%`;
}

import type { ReportSummary } from './report-history';

export const demoReports: readonly ReportSummary[] = [
  { id: 'my-headcount', scope: 'owned', title: 'Численность по подразделениям', author: 'Анна Белова', updated: '2026-12-12', type: 'table', view: 'Таблица', rows: 6, demoHref: '/workspace' },
  { id: 'my-turnover', scope: 'owned', title: 'Динамика текучести персонала', author: 'Анна Белова', updated: '2026-12-11', type: 'chart', view: 'Линейный график', rows: 12 },
  { id: 'my-structure', scope: 'owned', title: 'Структура персонала', author: 'Анна Белова', updated: '2026-12-10', type: 'chart', view: 'Кольцевая диаграмма', rows: 6 },
  { id: 'my-vacancies', scope: 'owned', title: 'Открытые вакансии', author: 'Анна Белова', updated: '2026-12-09', type: 'table', view: 'Таблица', rows: 8 },
  { id: 'my-hiring', scope: 'owned', title: 'Динамика найма', author: 'Анна Белова', updated: '2026-12-08', type: 'chart', view: 'График', rows: 6 },
  { id: 'shared-headcount', scope: 'shared', title: 'Численность по подразделениям', author: 'Дмитрий Соколов', updated: '2026-12-12', type: 'table', view: 'Таблица', rows: 6 },
  { id: 'shared-hiring', scope: 'shared', title: 'Динамика найма', author: 'Мария Волкова', updated: '2026-12-10', type: 'chart', view: 'График', rows: 6 },
  { id: 'shared-vacancies', scope: 'shared', title: 'Открытые вакансии', author: 'Илья Петров', updated: '2026-12-09', type: 'table', view: 'Таблица', rows: 8 },
];

export const sharedAuthors = Array.from(new Set(demoReports.filter(({ scope }) => scope === 'shared').map(({ author }) => author)))
  .sort((left, right) => left.localeCompare(right, 'ru'));

export const initialDemoFavorites = ['my-headcount', 'my-structure', 'shared-hiring'];

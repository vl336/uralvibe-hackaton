export const demoProfile = {
  initials: 'АБ',
  name: 'Анна Белова',
  role: 'HR-аналитик',
  email: 'a.belova@example.com',
  status: 'Активен',
  permissions: [
    {
      title: 'Кадровые показатели',
      description: 'Численность, вакансии, найм, увольнения и текучесть.',
      allowed: true,
    },
    {
      title: 'Доступные подразделения',
      description: 'Разработка и Продажи · назначено администратором.',
      allowed: true,
    },
    {
      title: 'Зарплатные показатели',
      description: 'Оклады, средние оклады, ФОТ и зарплатные вилки закрыты.',
      allowed: false,
    },
  ],
};

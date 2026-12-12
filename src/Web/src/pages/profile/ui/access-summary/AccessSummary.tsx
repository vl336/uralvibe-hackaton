import type { User } from '@/entities/user';
import paper from '../../assets/access-paper.png';
import check from '../../assets/check.svg';
import lock from '../../assets/lock.svg';
import { ProfileCard } from '../profile-card/ProfileCard';
import styles from './AccessSummary.module.css';

type AccessItem = {
  title: string;
  description: string;
  allowed: boolean;
};

function buildAccessItems(user: User): AccessItem[] {
  const canExecuteAnalytics = user.permissions.includes('analytics.execute');
  const canManageRoles = user.permissions.includes('access.roles.manage');
  const canShareReports = user.permissions.includes('reports.share');

  let scopeItem: AccessItem;
  if (!canExecuteAnalytics) {
    scopeItem = {
      title: 'Доступные подразделения',
      description: 'Подразделения не назначены.',
      allowed: false,
    };
  } else if (user.allOrganizations) {
    scopeItem = {
      title: 'Доступные подразделения',
      description: 'Вся компания · без ограничений по подразделениям.',
      allowed: true,
    };
  } else if (user.organizationScopes.length > 0) {
    const scopesText = user.organizationScopes
      .map((scope) => `#${scope.organizationUnitId}${scope.includeChildren ? ' (с дочерними)' : ''}`)
      .join(', ');
    scopeItem = {
      title: 'Доступные подразделения',
      description: `Подразделения: ${scopesText}.`,
      allowed: true,
    };
  } else {
    scopeItem = {
      title: 'Доступные подразделения',
      description: 'Подразделения не назначены.',
      allowed: false,
    };
  }

  const items: AccessItem[] = [
    {
      title: 'Кадровые показатели',
      description: canExecuteAnalytics
        ? 'Численность, вакансии, найм, увольнения и текучесть.'
        : 'Доступ к аналитике закрыт. Обратитесь к администратору для назначения роли.',
      allowed: canExecuteAnalytics,
    },
    scopeItem,
  ];

  if (user.role === 'ADMIN') {
    items.push({
      title: 'Управление ролями',
      description: canManageRoles
        ? 'Назначение ролей, прав и подразделений пользователям.'
        : 'Управление ролями недоступно.',
      allowed: canManageRoles,
    });
  } else if (user.role === 'HR') {
    items.push({
      title: 'Зарплатные показатели',
      description: 'Оклады, средние оклады, ФОТ и зарплатные вилки закрыты для роли HR.',
      allowed: false,
    });
    items.push({
      title: 'Статистика использования',
      description: user.canViewUsage
        ? 'Доступен дашборд использования ассистента и качества ответов.'
        : 'Дашборд использования доступен только при доступе ко всей компании.',
      allowed: user.canViewUsage,
    });
  } else if (user.role === 'MANAGER') {
    items.push({
      title: 'Публикация отчётов',
      description: canShareReports
        ? 'Разрешено делиться отчётами с коллегами.'
        : 'Доступны только личные отчёты без публикации другим пользователям.',
      allowed: canShareReports,
    });
  } else {
    items.push({
      title: 'Доступ к отчётам и администрированию',
      description: 'Роль участника не даёт доступа к HR-данным до назначения роли.',
      allowed: false,
    });
  }

  return items;
}

export function AccessSummary({ user }: { user: User }) {
  const permissions = buildAccessItems(user);

  return (
    <ProfileCard title="Мои права доступа" paper={paper} className={styles.access}>
      <p className={styles.caption}>Какие данные агент может использовать от вашего имени.</p>
      <ul className={styles.permissions}>
        {permissions.map(({ title, description, allowed }) => (
          <li key={title}>
            <span className={styles.icon}><img src={allowed ? check : lock} alt="" /></span>
            <div>
              <p className={styles.title}>{title}</p>
              <p className={styles.caption}>{description}</p>
            </div>
          </li>
        ))}
      </ul>
      <p className={styles.caption}>Если нужны дополнительные права, обратитесь к администратору.</p>
    </ProfileCard>
  );
}

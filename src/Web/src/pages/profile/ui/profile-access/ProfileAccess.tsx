import { getUserRoleLabel, type User } from '@/entities/user';
import paper from '../../assets/access-paper.png';
import styles from './ProfileAccess.module.css';

const permissionLabels = new Map([
  ['access.roles.manage', 'Управление ролями'],
  ['analytics.execute', 'Запуск аналитики'],
  ['reports.share', 'Предоставление доступа к отчётам'],
]);

export function ProfileAccess({ user }: { user: User }) {
  const { access } = user;

  return (
    <section className={styles.card} aria-labelledby="profile-access-title">
      <div className={styles.paper} aria-hidden="true"><img src={paper} alt="" /></div>
      <h2 id="profile-access-title">Мои права доступа</h2>
      <dl className={styles.fields}>
        <div className={styles.field}>
          <dt>Роль</dt>
          <dd>{getUserRoleLabel(user.role)}</dd>
        </div>
        {access && (
          <>
            <div className={styles.field}>
              <dt>Разрешения</dt>
              <dd>
                {access.permissions.length > 0 ? (
                  <ul>{access.permissions.map((permission) => (
                    <li key={permission}>{permissionLabels.get(permission) ?? permission}</li>
                  ))}</ul>
                ) : 'Разрешения не назначены'}
              </dd>
            </div>
            <div className={styles.field}>
              <dt>Доступные подразделения</dt>
              <dd>
                {access.allOrganizations ? 'Все подразделения' : access.organizationScopes.length > 0 ? (
                  <ul>{access.organizationScopes.map(({ organizationUnitId, includeChildren }) => (
                    <li key={organizationUnitId}>
                      Подразделение №{organizationUnitId}{includeChildren && ' и его дочерние подразделения'}
                    </li>
                  ))}</ul>
                ) : 'Доступ к подразделениям не предоставлен'}
              </dd>
            </div>
            {user.role === 'HR' && (
              <>
                <div className={styles.field}>
                  <dt>Зарплатные показатели</dt>
                  <dd>Доступ закрыт</dd>
                </div>
                <div className={styles.field}>
                  <dt>Статистика использования</dt>
                  <dd>{user.canViewUsage ? 'Доступна' : 'Недоступна'}</dd>
                </div>
              </>
            )}
          </>
        )}
      </dl>
      {!access && <p className={styles.status} role="status">Сведения о разрешениях и подразделениях недоступны.</p>}
    </section>
  );
}

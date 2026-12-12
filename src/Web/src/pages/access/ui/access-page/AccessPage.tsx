import { useState } from 'react';
import { useSearchParams } from 'react-router';
import { getUserRoleLabel } from '@/entities/user';
import { useAuth } from '@/features/auth';
import { AppSectionLayout } from '@/widgets/app-section-layout';
import paper from '../../assets/access-paper.png';
import styles from './AccessPage.module.css';

const permissionLabels = new Map([
  ['access.roles.manage', 'Управление ролями'],
  ['analytics.execute', 'Запуск аналитики'],
  ['reports.share', 'Предоставление доступа к отчётам'],
]);

export function AccessPage() {
  const { user, logout } = useAuth();
  const [params] = useSearchParams();
  const [notice, setNotice] = useState('');
  if (!user) return null;

  const role = getUserRoleLabel(user.role);
  const access = user.access;

  return (
    <AppSectionLayout
      section="access"
      breadcrumb="Права доступа"
      white={params.get('theme') === 'white'}
      role={role}
      notice={notice}
      onDismissNotice={() => setNotice('')}
      onNotifications={() => setNotice('Уведомления пока недоступны.')}
      onSignOut={() => void logout()}
    >
      <header className={styles.title}>
        <h1>Мои права доступа</h1>
      </header>
      <section className={styles.card} aria-label="Доступы аккаунта">
        <div className={styles.paper} aria-hidden="true"><img src={paper} alt="" /></div>
        <dl className={styles.fields}>
          <div className={styles.field}>
            <dt>Роль</dt>
            <dd>{role}</dd>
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
            </>
          )}
        </dl>
        {!access && <p className={styles.status} role="status">Сведения о разрешениях и подразделениях недоступны.</p>}
      </section>
    </AppSectionLayout>
  );
}

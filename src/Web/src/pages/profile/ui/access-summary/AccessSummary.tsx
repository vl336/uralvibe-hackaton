import { Button } from '@/shared/ui/button/Button';
import paper from '../../assets/access-paper.png';
import { useProfileAccess } from '../../model/use-profile-access';
import { ProfileCard } from '../profile-card/ProfileCard';
import styles from './AccessSummary.module.css';

const permissionLabels = new Map([
  ['access.roles.manage', 'Управление ролями'],
  ['analytics.execute', 'Запуск аналитики'],
  ['reports.share', 'Предоставление доступа к отчётам'],
]);

export function AccessSummary() {
  const { state, retry } = useProfileAccess();

  return (
    <ProfileCard title="Мои права доступа" paper={paper}>
      {state.status === 'loading' && <p className={styles.caption} role="status">Загружаем права доступа…</p>}
      {state.status === 'error' && (
        <div className={styles.error}>
          <p role="alert">Не удалось загрузить права доступа.</p>
          <Button size="compact" variant="secondary" onClick={retry}>Повторить</Button>
        </div>
      )}
      {state.status === 'loaded' && (
        <dl className={styles.permissions}>
          <div>
            <dt>Назначенные разрешения</dt>
            <dd>{state.access.role.permissions.map((code) => permissionLabels.get(code) ?? code).join(', ')
              || 'Разрешения не назначены'}</dd>
          </div>
          <div>
            <dt>Назначенные подразделения</dt>
            <dd>
              {state.access.allOrganizations ? 'Все подразделения'
                : state.access.organizationScopes.map(({ organizationUnitId, includeChildren }) =>
                  `№${organizationUnitId}${includeChildren ? ' с дочерними подразделениями' : ''}`)
                  .join(', ') || 'Подразделения не назначены'}
            </dd>
          </div>
          {state.access.role.dataGrants.length > 0 && (
            <div>
              <dt>Доступ к источникам данных</dt>
              <dd>
                <ul>
                  {state.access.role.dataGrants.map(({ sourceKey, operation, allowedColumns, allowedMetrics }) => (
                    <li key={`${sourceKey}:${operation}`}>
                      <p>{sourceKey} · {operation === 'read' ? 'чтение' : operation}</p>
                      {allowedColumns.length > 0 && <p>Колонки — {allowedColumns.join(', ')}</p>}
                      {allowedMetrics.length > 0 && <p>Метрики — {allowedMetrics.join(', ')}</p>}
                    </li>
                  ))}
                </ul>
              </dd>
            </div>
          )}
        </dl>
      )}
    </ProfileCard>
  );
}

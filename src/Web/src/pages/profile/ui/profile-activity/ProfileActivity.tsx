import paper from '../../assets/access-paper.png';
import { usePersonalUsage } from '../../api/use-personal-usage';
import { activityNumber } from '../../lib/activity-calendar';
import { ActivityCalendar } from '../activity-calendar/ActivityCalendar';
import { ProfileCard } from '../profile-card/ProfileCard';
import styles from './ProfileActivity.module.css';

export function ProfileActivity() {
  const { state, reload } = usePersonalUsage();

  return (
    <ProfileCard title="Моя активность" paper={paper} className={styles.activity}>
      {state.status === 'loading' && <p role="status">Загружаем активность…</p>}
      {state.status === 'error' && (
        <div className={styles.error}>
          <p role="alert">Не удалось загрузить активность.</p>
          <button type="button" onClick={reload}>Повторить</button>
        </div>
      )}
      {state.status === 'ready' && (
        <>
          <dl className={styles.totals}>
            <div>
              <dt>Запросы за всё время</dt>
              <dd>{activityNumber.format(state.data.totalRequests)}</dd>
            </div>
            <div>
              <dt>Токены за всё время</dt>
              <dd>{activityNumber.format(state.data.totalTokens)}</dd>
            </div>
          </dl>
          <ActivityCalendar data={state.data} />
        </>
      )}
    </ProfileCard>
  );
}

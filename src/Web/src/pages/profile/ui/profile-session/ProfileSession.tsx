import { Button } from '@/shared/ui/button/Button';
import paper from '../../assets/session-paper.png';
import { ProfileCard } from '../profile-card/ProfileCard';
import styles from './ProfileSession.module.css';

export function ProfileSession({ onSignOut }: { onSignOut: () => void }) {
  return (
    <ProfileCard title="Безопасность" paper={paper} className={styles.session}>
      <div className={styles.status}>
        <span>Текущая сессия</span>
        <span>Активна</span>
      </div>
      <p className={styles.caption}>При выходе текущая сессия будет завершена.</p>
      <div className={styles.actions}>
        <Button variant="secondary" onClick={onSignOut}>Выйти из аккаунта</Button>
      </div>
    </ProfileCard>
  );
}

import { Button } from '@/shared/ui/button/Button';
import paper from '../../assets/profile-paper.png';
import { demoProfile } from '../../model/demo-profile';
import { ProfileCard } from '../profile-card/ProfileCard';
import styles from './ProfileDetails.module.css';

export function ProfileDetails({ onUnavailable }: { onUnavailable: () => void }) {
  const { initials, name, role, email, status } = demoProfile;

  return (
    <ProfileCard title="Профиль" paper={paper} className={styles.details}>
      <div className={styles.identity}>
        <span className={styles.avatar} aria-hidden="true">{initials}</span>
        <div className={styles.person}>
          <p>{name}</p>
          <p>{role}</p>
        </div>
        <div className={styles.actions}>
          <Button size="compact" variant="secondary" onClick={onUnavailable}>Изменить фото</Button>
          <Button size="compact" variant="secondary" onClick={onUnavailable}>Изменить имя</Button>
        </div>
      </div>
      <dl className={styles.fields}>
        <div><dt>Электронная почта</dt><dd>{email}</dd></div>
        <div><dt>Статус аккаунта</dt><dd>{status}</dd></div>
      </dl>
      <p className={styles.caption}>Роль и права назначает администратор. Показаны демоданные.</p>
    </ProfileCard>
  );
}

import { formatUserRole, type User } from '@/entities/user';
import { Button } from '@/shared/ui/button/Button';
import paper from '../../assets/profile-paper.png';
import { ProfileCard } from '../profile-card/ProfileCard';
import styles from './ProfileDetails.module.css';

function getInitials(name: string): string {
  const parts = name.trim().split(/\s+/).filter(Boolean);
  if (parts.length === 0) return '?';
  if (parts.length === 1) return parts[0].slice(0, 2).toUpperCase();
  return `${parts[0][0]}${parts[1][0]}`.toUpperCase();
}

export function ProfileDetails({ user, onUnavailable }: { user: User; onUnavailable: () => void }) {
  const initials = getInitials(user.name);
  const roleLabel = formatUserRole(user.role);

  return (
    <ProfileCard title="Профиль" paper={paper} className={styles.details}>
      <div className={styles.identity}>
        <span className={styles.avatar} aria-hidden="true">{initials}</span>
        <div className={styles.person}>
          <p>{user.name}</p>
          <p>{roleLabel}</p>
        </div>
        <div className={styles.actions}>
          <Button size="compact" variant="secondary" onClick={onUnavailable}>Изменить фото</Button>
          <Button size="compact" variant="secondary" onClick={onUnavailable}>Изменить имя</Button>
        </div>
      </div>
      <dl className={styles.fields}>
        <div><dt>Электронная почта</dt><dd>{user.email}</dd></div>
        <div><dt>Статус аккаунта</dt><dd>Активен</dd></div>
      </dl>
      <p className={styles.caption}>Роль и права назначает администратор.</p>
    </ProfileCard>
  );
}

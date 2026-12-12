import { useState } from 'react';
import { Button } from '@/shared/ui/button/Button';
import paper from '../../assets/session-paper.png';
import { ChangePasswordDialog } from '../change-password-dialog/ChangePasswordDialog';
import { ProfileCard } from '../profile-card/ProfileCard';
import styles from './ProfileSession.module.css';

type ProfileSessionProps = {
  onSignOut: () => void;
  onPasswordChanged: () => void;
};

export function ProfileSession({ onSignOut, onPasswordChanged }: ProfileSessionProps) {
  const [passwordDialogOpen, setPasswordDialogOpen] = useState(false);

  return (
    <ProfileCard title="Безопасность" paper={paper} className={styles.session}>
      <div className={styles.status}>
        <span>Текущая сессия</span>
        <span>Активна</span>
      </div>
      <p className={styles.caption}>При выходе текущая сессия будет завершена.</p>
      <div className={styles.actions}>
        <Button variant="secondary" onClick={() => setPasswordDialogOpen(true)}>
          Поменять пароль
        </Button>
        <Button variant="secondary" onClick={onSignOut}>
          Выйти из аккаунта
        </Button>
      </div>
      <ChangePasswordDialog
        open={passwordDialogOpen}
        onClose={() => setPasswordDialogOpen(false)}
        onSuccess={onPasswordChanged}
      />
    </ProfileCard>
  );
}

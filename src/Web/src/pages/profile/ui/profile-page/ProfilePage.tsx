import { useState } from 'react';
import { useSearchParams } from 'react-router';
import { getUserInitials, getUserRoleLabel } from '@/entities/user';
import { useAuth } from '@/features/auth';
import { AppSectionLayout } from '@/widgets/app-section-layout';
import { ProfileAccess } from '../profile-access/ProfileAccess';
import { ProfileActivity } from '../profile-activity/ProfileActivity';
import { ProfileAppearance } from '../profile-appearance/ProfileAppearance';
import { ProfileDetails } from '../profile-details/ProfileDetails';
import { ProfileSession } from '../profile-session/ProfileSession';
import styles from './ProfilePage.module.css';

export function ProfilePage() {
  const [params, setParams] = useSearchParams();
  const { user, changeName, logout } = useAuth();
  const [notice, setNotice] = useState('');
  const theme = params.get('theme') === 'white' ? 'white' : 'paper';

  if (!user) return null;

  const role = getUserRoleLabel(user.role);
  const initials = getUserInitials(user.name);

  function changeTheme(nextTheme: 'paper' | 'white') {
    setParams((current) => {
      const next = new URLSearchParams(current);
      next.set('theme', nextTheme);
      return next;
    }, { replace: true });
  }

  function signOut() {
    void logout();
  }

  return (
    <AppSectionLayout
      section="settings"
      breadcrumb={'Настройки\u00a0 / \u00a0Личный кабинет'}
      white={theme === 'white'}
      role={role}
      notice={notice}
      onDismissNotice={() => setNotice('')}
    >
      <div className={styles.title}>
        <h1>Личный кабинет</h1>
        <p>Ваш профиль и настройки рабочего пространства.</p>
      </div>
      <div className={styles.cards}>
        <ProfileDetails key={user.id} name={user.name} email={user.email} role={role}
          initials={initials} onChangeName={changeName} />
        <ProfileAppearance theme={theme} onTheme={changeTheme} />
        <ProfileAccess user={user} />
        <ProfileSession
          onSignOut={signOut}
          onPasswordChanged={() => setNotice('Пароль успешно изменён.')}
        />
        <ProfileActivity key={`activity-${user.id}`} />
      </div>
    </AppSectionLayout>
  );
}

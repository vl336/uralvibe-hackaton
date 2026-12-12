import { useState } from 'react';
import { useSearchParams } from 'react-router';
import { formatUserRole } from '@/entities/user';
import { useAuth } from '@/features/auth';
import { AppSectionLayout } from '@/widgets/app-section-layout';
import { AccessAdminPanel } from '../access-admin-panel/AccessAdminPanel';
import { AccessSummary } from '../access-summary/AccessSummary';
import { ProfileAppearance } from '../profile-appearance/ProfileAppearance';
import { ProfileDetails } from '../profile-details/ProfileDetails';
import { ProfileSession } from '../profile-session/ProfileSession';
import styles from './ProfilePage.module.css';

export function ProfilePage() {
  const [params, setParams] = useSearchParams();
  const { user, logout } = useAuth();
  const [notice, setNotice] = useState('');
  const theme = params.get('theme') === 'white' ? 'white' : 'paper';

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
      role={user ? formatUserRole(user.role) : ''}
      notice={notice}
      onDismissNotice={() => setNotice('')}
      onNotifications={() => setNotice('Уведомлений пока нет.')}
      onSignOut={signOut}
    >
      <div className={styles.title}>
        <h1>Личный кабинет</h1>
        <p>Ваш профиль, доступ к данным и настройки рабочего пространства.</p>
      </div>
      <div className={styles.cards}>
        {user && (
          <>
            <ProfileDetails user={user} onUnavailable={() => setNotice('Изменение профиля пока недоступно.')} />
            <ProfileAppearance theme={theme} onTheme={changeTheme} />
            <AccessSummary user={user} />
            {user.permissions.includes('access.roles.manage') && (
              <AccessAdminPanel onNotice={setNotice} />
            )}
          </>
        )}
        <ProfileSession onSignOut={signOut} />
      </div>
    </AppSectionLayout>
  );
}

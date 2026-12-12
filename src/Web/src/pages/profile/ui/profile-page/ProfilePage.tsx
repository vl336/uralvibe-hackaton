import { useState } from 'react';
import { useNavigate, useSearchParams } from 'react-router';
import { AppSectionLayout } from '@/widgets/app-section-layout';
import { demoProfile } from '../../model/demo-profile';
import { AccessSummary } from '../access-summary/AccessSummary';
import { ProfileAppearance } from '../profile-appearance/ProfileAppearance';
import { ProfileDetails } from '../profile-details/ProfileDetails';
import { ProfileSession } from '../profile-session/ProfileSession';
import styles from './ProfilePage.module.css';

export function ProfilePage() {
  const [params, setParams] = useSearchParams();
  const navigate = useNavigate();
  const [notice, setNotice] = useState('');
  const theme = params.get('theme') === 'white' ? 'white' : 'paper';
  const themeSearch = theme === 'white' ? '?theme=white' : '';

  function changeTheme(nextTheme: 'paper' | 'white') {
    setParams((current) => {
      const next = new URLSearchParams(current);
      next.set('theme', nextTheme);
      return next;
    }, { replace: true });
  }

  function signOut() {
    void navigate({ pathname: '/login', search: themeSearch }, { replace: true });
  }

  return (
    <AppSectionLayout
      section="settings"
      breadcrumb={'Настройки  /  Личный кабинет'}
      white={theme === 'white'}
      role={demoProfile.role}
      notice={notice}
      onDismissNotice={() => setNotice('')}
      onNotifications={() => setNotice('В демоверсии нет уведомлений.')}
      onSignOut={signOut}
    >
      <div className={styles.title}>
        <h1>Личный кабинет</h1>
        <p>Ваш профиль, доступ к данным и настройки рабочего пространства.</p>
      </div>
      <div className={styles.cards}>
        <ProfileDetails onUnavailable={() => setNotice('Изменение профиля недоступно в демоверсии.')} />
        <ProfileAppearance theme={theme} onTheme={changeTheme} />
        <AccessSummary />
        <ProfileSession onSignOut={signOut} />
      </div>
    </AppSectionLayout>
  );
}

import { useState } from 'react';
import { useNavigate, useSearchParams } from 'react-router';
import grain from '@/shared/styles/page-grain.module.css';
import { AccessSummary } from '../access-summary/AccessSummary';
import { ProfileAppearance } from '../profile-appearance/ProfileAppearance';
import { ProfileDetails } from '../profile-details/ProfileDetails';
import { ProfileSession } from '../profile-session/ProfileSession';
import { ProfileSidebar } from '../profile-sidebar/ProfileSidebar';
import { ProfileToolbar } from '../profile-toolbar/ProfileToolbar';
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
    <div className={`${styles.shell} ${grain.grain}`}>
      <ProfileSidebar white={theme === 'white'} search={themeSearch} />
      <main className={styles.main}>
        <ProfileToolbar
          white={theme === 'white'}
          onNotifications={() => setNotice('В демоверсии нет уведомлений.')}
          onSignOut={signOut}
        />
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
        <div role="status" className={styles.notice} data-visible={Boolean(notice)}>
          {notice}
          {notice && <button type="button" onClick={() => setNotice('')} aria-label="Закрыть уведомление">×</button>}
        </div>
      </main>
    </div>
  );
}

import { useSearchParams } from 'react-router';
import { useAuth } from '@/features/auth';
import { AppSectionLayout } from '@/widgets/app-section-layout';
import { AccessSummary } from '../access-summary/AccessSummary';
import { ProfileAppearance } from '../profile-appearance/ProfileAppearance';
import { ProfileDetails } from '../profile-details/ProfileDetails';
import { ProfileSession } from '../profile-session/ProfileSession';
import styles from './ProfilePage.module.css';

const roleLabels = new Map([
  ['ADMIN', 'Администратор'],
  ['HR', 'HR'],
  ['MANAGER', 'Руководитель'],
  ['MEMBER', 'Участник'],
]);

export function ProfilePage() {
  const [params, setParams] = useSearchParams();
  const { user, changeName, logout } = useAuth();
  const theme = params.get('theme') === 'white' ? 'white' : 'paper';

  if (!user) return null;

  const role = roleLabels.get(user.role) ?? user.role;
  const initials = user.name.match(/\S+/gu)?.slice(0, 2)
    .map((word) => Array.from(word)[0]).join('').toLocaleUpperCase('ru') ?? '';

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
      breadcrumb={'Настройки  /  Личный кабинет'}
      white={theme === 'white'}
      role={role}
      accountInitials={initials}
      onSignOut={signOut}
    >
      <div className={styles.title}>
        <h1>Личный кабинет</h1>
        <p>Ваш профиль, доступ к данным и настройки рабочего пространства.</p>
      </div>
      <div className={styles.cards}>
        <ProfileDetails key={user.id} name={user.name} email={user.email} role={role}
          initials={initials} onChangeName={changeName} />
        <ProfileAppearance theme={theme} onTheme={changeTheme} />
        <AccessSummary key={user.id} />
        <ProfileSession onSignOut={signOut} />
      </div>
    </AppSectionLayout>
  );
}

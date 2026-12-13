import { useLocation, useNavigate } from 'react-router';
import { getUserInitials } from '@/entities/user';
import { useAuth } from '@/features/auth';
import chevron from '@/shared/assets/icons/account-chevron-down.svg';
import { ActionMenu } from '@/shared/ui/action-menu/ActionMenu';
import avatarPaper from '../../assets/avatar-paper.svg';
import avatarWhite from '../../assets/avatar-white.svg';
import styles from './AccountControls.module.css';

export function AccountControls() {
  const { user, logout } = useAuth();
  const { pathname, search, hash, state } = useLocation();
  const navigate = useNavigate();
  const white = new URLSearchParams(search).get('theme') === 'white';
  const accountInitials = user ? getUserInitials(user.name) : '';

  function openProfile() {
    if (pathname === '/settings') return;
    void navigate({ pathname: '/settings', search: white ? '?theme=white' : '' });
  }

  function toggleTheme() {
    const params = new URLSearchParams(search);
    params.set('theme', white ? 'paper' : 'white');
    void navigate({ pathname, search: params.toString(), hash }, { replace: true, state });
  }

  return (
    <div className={styles.controls}>
      <ActionMenu
        label="Аккаунт"
        align="end"
        triggerClassName={styles.account}
        triggerContent={
          <>
            <span className={styles.avatar}>
              <img alt="" src={white ? avatarWhite : avatarPaper} />
              <span aria-hidden="true">{accountInitials}</span>
            </span>
            <img alt="" src={chevron} />
          </>
        }
        items={[
          { id: 'profile', label: 'Личный кабинет', onSelect: openProfile },
          { id: 'theme', label: 'Тема White', checked: white, onSelect: toggleTheme },
          { id: 'logout', label: 'Выйти', onSelect: () => void logout() },
        ]}
      />
    </div>
  );
}

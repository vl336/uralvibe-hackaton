import chevron from '@/shared/assets/icons/account-chevron-down.svg';
import { ActionMenu } from '@/shared/ui/action-menu/ActionMenu';
import avatarPaper from '../../assets/avatar-paper.svg';
import avatarWhite from '../../assets/avatar-white.svg';
import bell from '../../assets/bell.svg';
import unreadPaper from '../../assets/unread-paper.svg';
import unreadWhite from '../../assets/unread-white.svg';
import styles from './SectionToolbar.module.css';

type Props = {
  breadcrumb: string;
  white: boolean;
  onNotifications: () => void;
  onSignOut: () => void;
};

export function SectionToolbar({ breadcrumb, white, onNotifications, onSignOut }: Props) {
  return (
    <header className={styles.toolbar}>
      <p className={styles.breadcrumb}>{breadcrumb}</p>
      <div className={styles.controls}>
        <button type="button" className={styles.notifications} aria-label="Уведомления" onClick={onNotifications}>
          <img alt="" src={bell} />
          <img alt="" className={styles.unread} src={white ? unreadWhite : unreadPaper} />
        </button>
        <div className={styles.account}>
          <ActionMenu
            label="Аккаунт"
            triggerContent={
              <>
                <span className={styles.avatar}>
                  <img alt="" src={white ? avatarWhite : avatarPaper} />
                  <span aria-hidden="true">АВ</span>
                </span>
                <img alt="" src={chevron} />
              </>
            }
            items={[{ id: 'sign-out', label: 'Выйти из аккаунта', onSelect: onSignOut }]}
          />
        </div>
      </div>
    </header>
  );
}

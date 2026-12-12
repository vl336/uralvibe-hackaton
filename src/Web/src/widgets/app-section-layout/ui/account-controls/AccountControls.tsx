import type { ComponentProps } from 'react';
import chevron from '@/shared/assets/icons/account-chevron-down.svg';
import { ActionMenu } from '@/shared/ui/action-menu/ActionMenu';
import avatarPaper from '../../assets/avatar-paper.svg';
import avatarWhite from '../../assets/avatar-white.svg';
import bell from '../../assets/bell.svg';
import unreadPaper from '../../assets/unread-paper.svg';
import unreadWhite from '../../assets/unread-white.svg';
import styles from './AccountControls.module.css';

type Props = {
  white: boolean;
  onNotifications?: () => void;
  accountInitials?: string;
  items: ComponentProps<typeof ActionMenu>['items'];
};

export function AccountControls({ white, onNotifications, accountInitials = 'АВ', items }: Props) {
  return (
    <div className={styles.controls}>
      {onNotifications && (
        <button type="button" className={styles.notifications} aria-label="Уведомления" onClick={onNotifications}>
          <img alt="" src={bell} />
          <img alt="" className={styles.unread} src={white ? unreadWhite : unreadPaper} />
        </button>
      )}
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
        items={items}
      />
    </div>
  );
}

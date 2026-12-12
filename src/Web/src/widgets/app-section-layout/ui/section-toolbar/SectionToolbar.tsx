import { AccountControls } from '../account-controls/AccountControls';
import styles from './SectionToolbar.module.css';

type Props = {
  breadcrumb: string;
  white: boolean;
  accountInitials?: string;
  onNotifications?: () => void;
  onSignOut: () => void;
};

export function SectionToolbar({ breadcrumb, white, accountInitials, onNotifications, onSignOut }: Props) {
  return (
    <header className={styles.toolbar}>
      <p className={styles.breadcrumb}>{breadcrumb}</p>
      <AccountControls white={white} accountInitials={accountInitials} onNotifications={onNotifications}
        items={[{ id: 'sign-out', label: 'Выйти из аккаунта', onSelect: onSignOut }]} />
    </header>
  );
}

import { AccountControls } from '../account-controls/AccountControls';
import styles from './SectionToolbar.module.css';

type Props = {
  breadcrumb: string;
  onNotifications?: () => void;
};

export function SectionToolbar({ breadcrumb, onNotifications }: Props) {
  return (
    <header className={styles.toolbar}>
      <p className={styles.breadcrumb}>{breadcrumb}</p>
      <AccountControls onNotifications={onNotifications} />
    </header>
  );
}

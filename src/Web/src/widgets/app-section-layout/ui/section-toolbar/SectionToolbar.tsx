import { AccountControls } from '../account-controls/AccountControls';
import styles from './SectionToolbar.module.css';

type Props = {
  breadcrumb: string;
};

export function SectionToolbar({ breadcrumb }: Props) {
  return (
    <header className={styles.toolbar}>
      <p className={styles.breadcrumb}>{breadcrumb}</p>
      <AccountControls />
    </header>
  );
}

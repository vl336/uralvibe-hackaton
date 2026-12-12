import type { ReactNode } from 'react';
import grain from '@/shared/styles/page-grain.module.css';
import { SectionSidebar } from '../section-sidebar/SectionSidebar';
import { SectionToolbar } from '../section-toolbar/SectionToolbar';
import styles from './AppSectionLayout.module.css';

type Props = {
  section: 'reports' | 'access' | 'settings';
  breadcrumb: string;
  white: boolean;
  role: string;
  notice: string;
  onDismissNotice: () => void;
  onNotifications: () => void;
  onSignOut: () => void;
  children: ReactNode;
};

export function AppSectionLayout({
  section, breadcrumb, white, role, notice, onDismissNotice, onNotifications, onSignOut, children,
}: Props) {
  return (
    <div className={`${styles.shell} ${grain.grain}`}>
      <SectionSidebar section={section} white={white} role={role} />
      <main className={styles.main}>
        <SectionToolbar
          breadcrumb={breadcrumb}
          white={white}
          onNotifications={onNotifications}
          onSignOut={onSignOut}
        />
        {children}
        <div role="status" className={styles.notice} data-visible={Boolean(notice)}>
          {notice}
          {notice && <button type="button" onClick={onDismissNotice} aria-label="Закрыть уведомление">×</button>}
        </div>
      </main>
    </div>
  );
}

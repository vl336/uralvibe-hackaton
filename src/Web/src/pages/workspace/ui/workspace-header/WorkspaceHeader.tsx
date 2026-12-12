import { ActionMenu } from '@/shared/ui/action-menu/ActionMenu';
import { Button } from '@/shared/ui/button/Button';
import avatarPaper from '../../assets/avatar.svg';
import avatarWhite from '../../assets/avatar-white.svg';
import bell from '../../assets/bell.svg';
import chevron from '../../assets/chevron-down.svg';
import share from '../../assets/share.svg';
import unreadPaper from '../../assets/unread.svg';
import unreadWhite from '../../assets/unread-white.svg';
import styles from './WorkspaceHeader.module.css';

type Props = {
  title: string;
  saved: boolean;
  hasReport: boolean;
  isSaving: boolean;
  white: boolean;
  userInitials: string;
  onSave: () => void;
  onShare: () => void;
  onExport: (format: 'csv' | 'sql') => void;
  onTheme: () => void;
  onLogout: () => void;
  onNotifications: () => void;
};

export function WorkspaceHeader({
  title,
  saved,
  hasReport,
  isSaving,
  white,
  userInitials,
  onSave,
  onShare,
  onExport,
  onTheme,
  onLogout,
  onNotifications,
}: Props) {
  const statusText = saved ? 'Сохранён' : hasReport ? 'Черновик' : 'Не сохранён';

  return (
    <header className={styles.header}>
      <div className={styles.identity}>
        <h1>{title}</h1>
        <span>{statusText}</span>
      </div>
      <div className={styles.actions}>
        <Button variant="secondary" size="compact" className={styles.save} onClick={onSave} disabled={isSaving}>
          {isSaving ? 'Сохранение…' : saved ? 'Сохранить изменения' : 'Сохранить отчёт'}
        </Button>
        <Button variant="secondary" size="compact" className={styles.share} aria-label="Поделиться отчётом" onClick={onShare}>
          <img alt="" src={share} />
        </Button>
        <ActionMenu label="Экспорт результата" triggerContent={<>Экспорт <img alt="" src={chevron} /></>} items={[
          { id: 'xlsx', label: 'Excel', hint: 'Требуется сервер', disabled: true, onSelect: () => undefined },
          { id: 'csv', label: 'CSV', onSelect: () => onExport('csv') },
          { id: 'sql', label: 'SQL', onSelect: () => onExport('sql') },
        ]} />
        <Button size="compact" variant="secondary" className={styles.bell} aria-label="Уведомления" onClick={onNotifications}>
          <img alt="" src={bell} />
          <img alt="" className={styles.unread} src={white ? unreadWhite : unreadPaper} />
        </Button>
        <div className={styles.account}>
          <ActionMenu
            label="Аккаунт"
            triggerContent={
              <>
                <span className={styles.avatar}>
                  <img alt="" src={white ? avatarWhite : avatarPaper} />
                  <span>{userInitials}</span>
                </span>
                <img alt="" src={chevron} />
              </>
            }
            items={[
              { id: 'theme', label: white ? 'Тема Paper' : 'Тема White', onSelect: onTheme },
              { id: 'logout', label: 'Выйти', onSelect: onLogout },
            ]}
          />
        </div>
      </div>
    </header>
  );
}

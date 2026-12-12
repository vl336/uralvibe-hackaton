import type { Ref } from 'react';
import { ActionMenu } from '@/shared/ui/action-menu/ActionMenu';
import { Button } from '@/shared/ui/button/Button';
import { AccountControls } from '@/widgets/app-section-layout';
import chevron from '../../assets/chevron-down.svg';
import share from '../../assets/share.svg';
import styles from './WorkspaceHeader.module.css';

type Props = {
  title: string;
  saved: boolean;
  hasReport: boolean;
  isSaving: boolean;
  white: boolean;
  onOpenChat?: () => void;
  chatButtonRef: Ref<HTMLButtonElement>;
  onSave: () => void;
  onShare: () => void;
  onExport: (format: 'csv' | 'sql') => void;
  onTheme: () => void;
  onProfile: () => void;
  onLogout: () => void;
  onNotifications: () => void;
};

export function WorkspaceHeader({
  title,
  saved,
  hasReport,
  isSaving,
  white,
  onOpenChat,
  chatButtonRef,
  onSave,
  onShare,
  onExport,
  onTheme,
  onProfile,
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
        {onOpenChat && (
          <Button
            ref={chatButtonRef}
            variant="secondary"
            size="compact"
            aria-controls="workspace-chat"
            aria-expanded={false}
            onClick={onOpenChat}
          >
            Открыть чат
          </Button>
        )}
        <Button variant="secondary" size="compact" className={styles.save} onClick={onSave} disabled={isSaving}>
          {isSaving ? 'Сохранение…' : saved ? 'Сохранить изменения' : 'Сохранить отчёт'}
        </Button>
        <Button variant="secondary" size="compact" className={styles.share} aria-label="Поделиться отчётом" onClick={onShare}>
          <img alt="" src={share} />
        </Button>
        <ActionMenu
          label="Экспорт результата"
          triggerContent={<>Экспорт <img alt="" src={chevron} /></>}
          items={[
            { id: 'xlsx', label: 'Excel', hint: 'Требуется сервер', disabled: true, onSelect: () => undefined },
            { id: 'csv', label: 'CSV', onSelect: () => onExport('csv') },
            { id: 'sql', label: 'SQL', onSelect: () => onExport('sql') },
          ]}
        />
        <AccountControls
          white={white}
          onNotifications={onNotifications}
          items={[
            { id: 'profile', label: 'Личный кабинет', onSelect: onProfile },
            { id: 'theme', label: white ? 'Тема Paper' : 'Тема White', onSelect: onTheme },
            { id: 'logout', label: 'Выйти', onSelect: onLogout },
          ]}
        />
      </div>
    </header>
  );
}

import type { Ref } from 'react';
import type { ExportFormat } from '@/features/export-result';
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
  onOpenChat?: () => void;
  chatButtonRef: Ref<HTMLButtonElement>;
  onSave: () => void;
  onShare: () => void;
  onExport: (format: ExportFormat) => Promise<void>;
  onNotifications: () => void;
};

export function WorkspaceHeader({
  title,
  saved,
  hasReport,
  isSaving,
  onOpenChat,
  chatButtonRef,
  onSave,
  onShare,
  onExport,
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
            { id: 'xlsx', label: 'Excel', onSelect: () => void onExport('xlsx') },
            { id: 'csv', label: 'CSV', onSelect: () => void onExport('csv') },
            { id: 'sql', label: 'SQL', onSelect: () => void onExport('sql') },
          ]}
        />
        <AccountControls onNotifications={onNotifications} />
      </div>
    </header>
  );
}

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
  canEdit: boolean;
  hasReport: boolean;
  hasUnsavedChanges: boolean;
  isSaving: boolean;
  onOpenChat?: () => void;
  chatButtonRef: Ref<HTMLButtonElement>;
  onSave: () => void;
  onDiscard?: () => void;
  onRename?: () => void;
  onShare: () => void;
  onExport: (format: ExportFormat) => Promise<void>;
  onNotifications: () => void;
};

export function WorkspaceHeader({
  title,
  saved,
  canEdit,
  hasReport,
  hasUnsavedChanges,
  isSaving,
  onOpenChat,
  chatButtonRef,
  onSave,
  onDiscard,
  onRename,
  onShare,
  onExport,
  onNotifications,
}: Props) {
  const statusText = saved
    ? hasUnsavedChanges
      ? 'Есть несохранённые изменения'
      : 'Сохранён'
    : hasReport
      ? 'Черновик'
      : 'Не сохранён';

  return (
    <header className={styles.header}>
      <div className={styles.identity}>
        <div className={styles.titleRow}>
          <h1>{title}</h1>
          {saved && canEdit && onRename && (
            <button
              type="button"
              className={styles.rename}
              aria-label="Переименовать отчёт"
              title="Переименовать отчёт"
              onClick={onRename}
            >
              <svg width="14" height="14" viewBox="0 0 16 16" fill="none" aria-hidden="true">
                <path
                  d="M11.5 2.5a1.414 1.414 0 0 1 2 2L5.25 12.75l-2.75.75.75-2.75L11.5 2.5Z"
                  stroke="currentColor"
                  strokeWidth="1.4"
                  strokeLinecap="round"
                  strokeLinejoin="round"
                />
              </svg>
            </button>
          )}
        </div>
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
        {saved && canEdit && hasUnsavedChanges && onDiscard && (
          <Button variant="secondary" size="compact" onClick={onDiscard} disabled={isSaving}>
            Отменить изменения
          </Button>
        )}
        {(!saved || canEdit) && (
          <Button
            variant="secondary"
            size="compact"
            className={styles.save}
            onClick={onSave}
            disabled={isSaving || (saved && !hasUnsavedChanges)}
          >
            {isSaving ? 'Сохранение…' : saved ? 'Сохранить изменения' : 'Сохранить отчёт'}
          </Button>
        )}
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

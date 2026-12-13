import type { Ref } from 'react';
import { ReportFavoriteButton, type Report } from '@/entities/report';
import type { ExportFormat } from '@/features/export-result';
import { ActionMenu } from '@/shared/ui/action-menu/ActionMenu';
import { Button } from '@/shared/ui/button/Button';
import { AccountControls } from '@/widgets/app-section-layout';
import chevron from '../../assets/chevron-down.svg';
import share from '../../assets/share.svg';
import styles from './WorkspaceHeader.module.css';

type Props = {
  title: string;
  report: Pick<Report, 'status' | 'isFavorite' | 'capabilities'> | null;
  hasUnsavedChanges: boolean;
  isSaving: boolean;
  isUpdatingFavorite: boolean;
  onToggleFavorite: () => void;
  onOpenChat?: () => void;
  dashboardMode?: 'chat' | 'link';
  chatButtonRef: Ref<HTMLButtonElement>;
  onSave: () => void;
  onDiscard?: () => void;
  onDelete: () => void;
  onRename?: () => void;
  onShare: () => void;
  onExport: (format: ExportFormat) => Promise<void>;
};

export function WorkspaceHeader({
  title,
  report,
  hasUnsavedChanges,
  isSaving,
  isUpdatingFavorite,
  onToggleFavorite,
  onOpenChat,
  dashboardMode,
  chatButtonRef,
  onSave,
  onDiscard,
  onRename,
  onDelete,
  onShare,
  onExport,
}: Props) {
  if (dashboardMode) return (
    <header className={styles.header}>
      <div className={styles.heading}>
        <h1>{dashboardMode === 'link' ? 'Дашборд по ссылке' : title}</h1>
        {dashboardMode === 'chat' && <span>Дашборды текущего диалога</span>}
      </div>
      <div className={styles.actions}>
        {onOpenChat && <Button ref={chatButtonRef} variant="secondary" size="compact" aria-controls="workspace-chat"
          aria-expanded={false} onClick={onOpenChat}>Открыть чат</Button>}
        <AccountControls />
      </div>
    </header>
  );

  const saved = report?.status === 'saved';
  const readOnly = report?.capabilities?.canEdit === false;
  const canEdit = !readOnly;
  const canShare = canEdit && report?.capabilities?.canShare !== false && (!saved || report?.capabilities?.canShare === true);
  const statusText = readOnly
    ? 'Только просмотр'
    : saved
      ? hasUnsavedChanges
        ? 'Есть несохранённые изменения'
        : 'Сохранён'
      : report
        ? 'Черновик'
        : 'Не сохранён';

  return (
    <header className={styles.header}>
      <div className={styles.identity}>
        <div className={styles.heading}>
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
            {saved && canEdit && (
              <button type="button" className={styles.rename} aria-label="Удалить отчёт" title="Удалить отчёт"
                disabled={isSaving} onClick={onDelete}>
                <svg width="16" height="16" viewBox="0 0 16 16" fill="none" stroke="currentColor"
                  strokeWidth="1.4" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
                  <path d="M2 4h12M6 4V2h4v2M4 4l.7 10h6.6L12 4M7 7v4M9 7v4" />
                </svg>
              </button>
            )}
          </div>
          <span>{statusText}</span>
        </div>
        {saved && report && (
          <ReportFavoriteButton
            title={title}
            isFavorite={report.isFavorite}
            disabled={isSaving || isUpdatingFavorite}
            onToggle={onToggleFavorite}
          />
        )}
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
          <Button variant="secondary" size="compact" onClick={onDiscard} disabled={isSaving || isUpdatingFavorite}>
            Отменить изменения
          </Button>
        )}
        {!readOnly && (
          <Button
            variant="secondary"
            size="compact"
            className={styles.save}
            onClick={onSave}
            disabled={isSaving || isUpdatingFavorite || (saved && !hasUnsavedChanges)}
          >
            {isSaving ? 'Сохранение…' : saved ? 'Сохранить изменения' : 'Сохранить отчёт'}
          </Button>
        )}
        {canShare && (
          <Button variant="secondary" size="compact" className={styles.share} aria-label="Поделиться отчётом" onClick={onShare}>
            <img alt="" src={share} />
          </Button>
        )}
        <ActionMenu
          label="Экспорт результата"
          triggerContent={<>Экспорт <img alt="" src={chevron} /></>}
          items={[
            { id: 'xlsx', label: 'Excel', onSelect: () => void onExport('xlsx') },
            { id: 'csv', label: 'CSV', onSelect: () => void onExport('csv') },
            { id: 'sql', label: 'SQL', onSelect: () => void onExport('sql') },
          ]}
        />
        <AccountControls />
      </div>
    </header>
  );
}

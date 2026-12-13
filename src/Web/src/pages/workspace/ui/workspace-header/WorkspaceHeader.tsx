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
  isSaving: boolean;
  isUpdatingFavorite: boolean;
  onToggleFavorite: () => void;
  onOpenChat?: () => void;
  chatButtonRef: Ref<HTMLButtonElement>;
  onSave: () => void;
  onShare: () => void;
  onExport: (format: ExportFormat) => Promise<void>;
  onNotifications: () => void;
};

export function WorkspaceHeader({
  title,
  report,
  isSaving,
  isUpdatingFavorite,
  onToggleFavorite,
  onOpenChat,
  chatButtonRef,
  onSave,
  onShare,
  onExport,
  onNotifications,
}: Props) {
  const saved = report?.status === 'saved';
  const readOnly = report?.capabilities?.canEdit === false;
  const canShare = !readOnly && report?.capabilities?.canShare !== false && (!saved || report?.capabilities?.canShare === true);
  const statusText = readOnly ? 'Только просмотр' : saved ? 'Сохранён' : report ? 'Черновик' : 'Не сохранён';

  return (
    <header className={styles.header}>
      <div className={styles.identity}>
        <div className={styles.heading}>
          <h1>{title}</h1>
          <span>{statusText}</span>
        </div>
        {saved && (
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
        {!readOnly && (
          <Button variant="secondary" size="compact" className={styles.save} onClick={onSave} disabled={isSaving || isUpdatingFavorite}>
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
        <AccountControls onNotifications={onNotifications} />
      </div>
    </header>
  );
}

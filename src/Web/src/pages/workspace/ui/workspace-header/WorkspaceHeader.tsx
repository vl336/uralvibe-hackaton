import type { Ref } from 'react';
import { ReportFavoriteButton, type Report } from '@/entities/report';
import { Button } from '@/shared/ui/button/Button';
import { AccountControls } from '@/widgets/app-section-layout';
import styles from './WorkspaceHeader.module.css';

type Props = {
  title: string;
  report: Pick<Report, 'status' | 'isFavorite' | 'capabilities'> | null;
  isSaving: boolean;
  isUpdatingFavorite: boolean;
  onToggleFavorite: () => void;
  onOpenChat?: () => void;
  chatButtonRef: Ref<HTMLButtonElement>;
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
  onNotifications,
}: Props) {
  const saved = report?.status === 'saved';
  const readOnly = report?.capabilities?.canEdit === false;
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
        <AccountControls onNotifications={onNotifications} />
      </div>
    </header>
  );
}

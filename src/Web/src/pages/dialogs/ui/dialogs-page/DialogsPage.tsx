import { useRef, useState } from 'react';
import { useNavigate, useSearchParams } from 'react-router';
import type { ConversationSummary } from '@/entities/analytics';
import { getUserRoleLabel } from '@/entities/user';
import { useAuth } from '@/features/auth';
import { SegmentedControl } from '@/shared/ui/segmented-control/SegmentedControl';
import { TextField } from '@/shared/ui/text-field/TextField';
import { Button } from '@/shared/ui/button/Button';
import { AppSectionLayout } from '@/widgets/app-section-layout';
import { useDialogs, type DialogChange } from '../../model/use-dialogs';
import { DialogActionDialog } from '../dialog-action-dialog/DialogActionDialog';
import { DialogList } from '../dialog-list/DialogList';
import styles from './DialogsPage.module.css';

export function DialogsPage() {
  const { user } = useAuth();
  const navigate = useNavigate();
  const [params] = useSearchParams();
  const white = params.get('theme') === 'white';
  const search = white ? '?theme=white' : '';
  const {
    items, loading, error, hasMore, loadMore, retry, changeDialog,
    archived, setArchived, search: query, setSearch,
  } = useDialogs();
  const [action, setAction] = useState<{ item: ConversationSummary; kind: DialogChange['kind'] } | null>(null);
  const newDialogButton = useRef<HTMLButtonElement>(null);

  function startDialog() {
    void navigate({ pathname: '/workspace', search, hash: '#workspace-chat' });
  }

  return (
    <AppSectionLayout
      section="dialogs"
      breadcrumb="Диалоги"
      white={white}
      role={user ? getUserRoleLabel(user.role) : ''}
    >
      <div className={styles.page}>
        <div className={styles.heading}>
          <h1>Диалоги</h1>
          <Button ref={newDialogButton} size="medium" onClick={startDialog}>+ Новый диалог</Button>
        </div>
        <div className={styles.filters}>
          <TextField compact type="search" maxLength={200} label="Поиск по названию или вопросу"
            value={query} onChange={(event) => setSearch(event.target.value)} />
          <SegmentedControl label="Раздел диалогов" options={[
            { value: 'active', label: 'Активные' }, { value: 'archive', label: 'Архив' },
          ]} value={archived ? 'archive' : 'active'} onChange={(value) => setArchived(value === 'archive')} />
        </div>
        {items.length > 0 && (
          <DialogList
            items={items}
            archived={archived}
            themeSearch={search}
            loading={loading}
            onAction={(item, kind) => setAction({ item, kind })}
          />
        )}
        {loading && items.length === 0 && (
          <p className={styles.message} role="status">Загружаем диалоги…</p>
        )}
        {error && (
          <div className={styles.message}>
            <p role="alert">{error}</p>
            <Button size="compact" variant="secondary" onClick={retry}>Повторить</Button>
          </div>
        )}
        {!loading && !error && !hasMore && items.length === 0 && (
          <p className={styles.message}>
            {query.trim() ? 'Диалоги не найдены.' : archived ? 'Архив пуст.' : 'Здесь появятся диалоги после первого ответа Metron.'}
          </p>
        )}
        {hasMore && !error && (
          <div className={styles.actions}>
            <Button size="compact" variant="secondary" disabled={loading} onClick={loadMore}>
              {loading ? 'Загрузка…' : 'Показать ещё'}
            </Button>
          </div>
        )}
        {action && (
          <DialogActionDialog
            kind={action.kind}
            title={action.item.title ?? action.item.firstQuestion}
            onConfirm={(change) => changeDialog(action.item.conversationId, change)}
            onClose={() => {
              if (!document.activeElement?.closest('main button')) newDialogButton.current?.focus();
              setAction(null);
            }}
          />
        )}
      </div>
    </AppSectionLayout>
  );
}

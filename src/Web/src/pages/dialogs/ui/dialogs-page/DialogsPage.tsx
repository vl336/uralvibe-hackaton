import { useNavigate, useSearchParams } from 'react-router';
import { getUserRoleLabel } from '@/entities/user';
import { useAuth } from '@/features/auth';
import { Button } from '@/shared/ui/button/Button';
import { AppSectionLayout } from '@/widgets/app-section-layout';
import { useDialogs } from '../../model/use-dialogs';
import { DialogList } from '../dialog-list/DialogList';
import styles from './DialogsPage.module.css';

export function DialogsPage() {
  const { user } = useAuth();
  const navigate = useNavigate();
  const [params] = useSearchParams();
  const white = params.get('theme') === 'white';
  const search = white ? '?theme=white' : '';
  const { items, loading, error, hasMore, loadMore, retry } = useDialogs();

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
          <Button size="medium" onClick={startDialog}>+ Новый диалог</Button>
        </div>
        {items.length > 0 && <DialogList items={items} themeSearch={search} />}
        {loading && items.length === 0 && (
          <p className={styles.message} role="status">Загружаем диалоги…</p>
        )}
        {error && (
          <div className={styles.message}>
            <p role="alert">{error}</p>
            <Button size="compact" variant="secondary" onClick={retry}>Повторить</Button>
          </div>
        )}
        {!loading && !error && items.length === 0 && (
          <p className={styles.message}>Здесь появятся диалоги после первого ответа Metron.</p>
        )}
        {hasMore && !error && (
          <div className={styles.actions}>
            <Button size="compact" variant="secondary" disabled={loading} onClick={loadMore}>
              {loading ? 'Загрузка…' : 'Показать ещё'}
            </Button>
          </div>
        )}
      </div>
    </AppSectionLayout>
  );
}

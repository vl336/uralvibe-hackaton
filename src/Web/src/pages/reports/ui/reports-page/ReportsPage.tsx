import { useState } from 'react';
import { useNavigate, useSearchParams } from 'react-router';
import type { ReportSummary } from '@/entities/report';
import { getUserRoleLabel } from '@/entities/user';
import { useAuth } from '@/features/auth';
import { DeleteReportDialog } from '@/features/delete-report';
import { Button } from '@/shared/ui/button/Button';
import { SegmentedControl } from '@/shared/ui/segmented-control/SegmentedControl';
import { AppSectionLayout } from '@/widgets/app-section-layout';
import { defaultFilters, filtersForScope, formatReportCount, hasReportFilters, type ReportScope } from '../../model/report-history';
import { useReportsCatalog } from '../../model/use-reports-catalog';
import { ReportFilters } from '../report-filters/ReportFilters';
import { ReportList } from '../report-list/ReportList';
import styles from './ReportsPage.module.css';

const scopes = [
  { value: 'owned', label: 'Мои отчёты' },
  { value: 'shared', label: 'Доступные мне' },
  { value: 'favorites', label: 'Избранное' },
] as const;

export function ReportsPage() {
  const { user, getAccessToken } = useAuth();
  const [deleting, setDeleting] = useState<ReportSummary | null>(null);
  const navigate = useNavigate();
  const [params, setParams] = useSearchParams();
  const [selectedFilters, setFilters] = useState(defaultFilters);
  const [notice, setNotice] = useState('');
  const scope = scopes.find((item) => item.value === params.get('scope'))?.value ?? 'owned';
  const filters = filtersForScope(selectedFilters, scope);
  const white = params.get('theme') === 'white';
  const search = white ? '?theme=white' : '';
  const {
    items, total, authors, isLoading, error, reload, toggleFavorite, pendingIds, offset, previousPage, nextPage,
  } = useReportsCatalog(scope, filters, setNotice);
  const paginated = total > items.length;
  const count = formatReportCount(total, ['отчёт', 'отчёта', 'отчётов']);

  function changeScope(nextScope: ReportScope) {
    setFilters(filtersForScope(filters, nextScope));
    setParams((current) => {
      const next = new URLSearchParams(current);
      if (nextScope === 'owned') next.delete('scope');
      else next.set('scope', nextScope);
      return next;
    });
  }

  function openReport(report: ReportSummary) {
    const nextParams = new URLSearchParams(search);
    nextParams.set('reportId', report.id);
    void navigate({
      pathname: '/workspace',
      search: `?${nextParams.toString()}`,
      hash: '#workspace-report',
    });
  }

  return (
    <AppSectionLayout
      section="reports"
      breadcrumb="Отчёты"
      white={white}
      role={user ? getUserRoleLabel(user.role) : ''}
      notice={notice}
      onDismissNotice={() => setNotice('')}
    >
      <div className={styles.page}>
        <div className={styles.heading}>
          <div>
            <h1>Отчёты</h1>
            <p>Сохранённые результаты аналитики и отчёты, которыми с вами поделились.</p>
          </div>
          <Button size="medium" className={styles.newRequest}
            onClick={() => void navigate({ pathname: '/workspace', search, hash: '#workspace-chat' })}>+ Новый запрос</Button>
        </div>
        <SegmentedControl
          className={styles.scope}
          label="Раздел отчётов"
          options={scopes}
          value={scope}
          onChange={changeScope}
        />
        <ReportFilters scope={scope} filters={filters} authors={authors} onChange={setFilters} />
        <ReportList
          scope={scope}
          reports={items}
          filtered={hasReportFilters(filters)}
          pendingIds={pendingIds}
          isLoading={isLoading}
          error={error}
          onRetry={reload}
          onToggleFavorite={(report) => void toggleFavorite(report)}
          onOpen={openReport}
          onDelete={setDeleting}
        />
        <div className={styles.footer}>
          <p className={styles.count} role="status">
            {error ? 'Не удалось загрузить отчёты' : isLoading ? 'Загрузка отчётов…'
              : paginated ? `${offset + 1}–${offset + items.length} из ${count}` : count}
          </p>
          {paginated && !error && (
            <nav className={styles.pagination} aria-label="Страницы каталога">
              <Button size="compact" variant="secondary" disabled={isLoading || offset === 0} onClick={previousPage}>Назад</Button>
              <Button size="compact" variant="secondary" disabled={isLoading || offset + items.length >= total} onClick={nextPage}>Далее</Button>
            </nav>
          )}
        </div>
      </div>
      {deleting && (
        <DeleteReportDialog report={deleting} getAccessToken={getAccessToken} onClose={() => setDeleting(null)}
          onDeleted={() => {
            setDeleting(null);
            if (offset > 0 && items.length === 1) previousPage();
            else reload();
            setNotice('Отчёт удалён.');
          }} />
      )}
    </AppSectionLayout>
  );
}

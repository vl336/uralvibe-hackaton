import { useEffect, useState } from 'react';
import { useNavigate, useSearchParams } from 'react-router';
import type { ReportSummary } from '@/entities/report';
import { useAuth } from '@/features/auth';
import { Button } from '@/shared/ui/button/Button';
import { SegmentedControl } from '@/shared/ui/segmented-control/SegmentedControl';
import { AppSectionLayout } from '@/widgets/app-section-layout';
import { defaultFilters, formatReportCount, type ReportScope } from '../../model/report-history';
import { useReportsCatalog } from '../../model/use-reports-catalog';
import { ReportFilters } from '../report-filters/ReportFilters';
import { ReportList } from '../report-list/ReportList';
import styles from './ReportsPage.module.css';

const scopes = [
  { value: 'owned', label: 'Мои отчёты' },
  { value: 'shared', label: 'Доступные мне' },
] as const;

export function ReportsPage() {
  const navigate = useNavigate();
  const { logout } = useAuth();
  const [params, setParams] = useSearchParams();
  const [filters, setFilters] = useState(defaultFilters);
  const [notice, setNotice] = useState('');
  const scope = params.get('scope') === 'shared' ? 'shared' : 'owned';
  const white = params.get('theme') === 'white';
  const search = white ? '?theme=white' : '';
  const { items, total, authors, isLoading, error, reload, toggleFavorite } = useReportsCatalog(
    scope,
    filters,
    setNotice,
  );

  useEffect(() => {
    if (scope === 'owned' && filters.author) {
      setFilters((current) => (current.author ? { ...current, author: '' } : current));
    }
  }, [scope, filters.author]);

  function changeScope(nextScope: ReportScope) {
    if (nextScope === 'owned' && filters.author) {
      setFilters((current) => ({ ...current, author: '' }));
    }
    setParams((current) => {
      const next = new URLSearchParams(current);
      if (nextScope === 'shared') next.set('scope', 'shared');
      else next.delete('scope');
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
      role="HR-аналитик"
      notice={notice}
      onDismissNotice={() => setNotice('')}
      onNotifications={() => setNotice('Уведомления пока не подключены.')}
      onSignOut={() => void logout()}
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
          isLoading={isLoading}
          error={error}
          onRetry={reload}
          onToggleFavorite={(id) => void toggleFavorite(id)}
          onOpen={openReport}
        />
        <p className={styles.count} role="status">
          {error
            ? 'Не удалось загрузить отчёты'
            : isLoading
              ? 'Загрузка отчётов…'
              : total > items.length
                ? `Показано ${items.length} из ${formatReportCount(total, ['отчёт', 'отчёта', 'отчётов'])}`
                : formatReportCount(total, ['отчёт', 'отчёта', 'отчётов'])}
        </p>
      </div>
    </AppSectionLayout>
  );
}

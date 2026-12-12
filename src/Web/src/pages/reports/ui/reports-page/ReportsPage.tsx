import { useState } from 'react';
import { useNavigate, useSearchParams } from 'react-router';
import { useAuth } from '@/features/auth';
import { Button } from '@/shared/ui/button/Button';
import { SegmentedControl } from '@/shared/ui/segmented-control/SegmentedControl';
import { AppSectionLayout } from '@/widgets/app-section-layout';
import { demoReports } from '../../model/demo-reports';
import { defaultFilters, formatReportCount, getVisibleReports, type ReportScope, type ReportSummary } from '../../model/report-history';
import { useDemoFavorites } from '../../model/use-demo-favorites';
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
  const { favorites, toggleFavorite } = useDemoFavorites();
  const scope = params.get('scope') === 'shared' ? 'shared' : 'owned';
  const white = params.get('theme') === 'white';
  const search = white ? '?theme=white' : '';
  const visible = getVisibleReports(demoReports, scope, filters, favorites);

  function changeScope(nextScope: ReportScope) {
    setParams((current) => {
      const next = new URLSearchParams(current);
      if (nextScope === 'shared') next.set('scope', 'shared');
      else next.delete('scope');
      return next;
    });
  }

  function openReport(report: ReportSummary) {
    if (report.demoHref) {
      void navigate({ pathname: report.demoHref, search, hash: '#workspace-report' });
      return;
    }
    setNotice('Для этого примера доступна только запись в истории.');
  }

  return (
    <AppSectionLayout
      section="reports"
      breadcrumb="Отчёты"
      white={white}
      role="HR-аналитик"
      notice={notice}
      onDismissNotice={() => setNotice('')}
      onNotifications={() => setNotice('В демоверсии нет уведомлений.')}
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
        <ReportFilters scope={scope} filters={filters} onChange={setFilters} />
        <ReportList scope={scope} reports={visible} favorites={favorites} onToggleFavorite={toggleFavorite} onOpen={openReport} />
        <p className={styles.count} role="status">
          {formatReportCount(visible.length, ['отчёт', 'отчёта', 'отчётов'])} · Демоданные
        </p>
      </div>
    </AppSectionLayout>
  );
}

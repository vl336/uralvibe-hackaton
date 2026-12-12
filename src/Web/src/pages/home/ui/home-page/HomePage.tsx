import { useState } from 'react';
import { useNavigate, useSearchParams } from 'react-router';
import { getUserRoleLabel } from '@/entities/user';
import { useAuth } from '@/features/auth';
import grain from '@/shared/styles/page-grain.module.css';
import { AccountControls, SectionSidebar } from '@/widgets/app-section-layout';
import { HeadcountCard } from '../headcount-card/HeadcountCard';
import { HomeHeader } from '../home-header/HomeHeader';
import { QueryComposer } from '../query-composer/QueryComposer';
import { RecentQueries } from '../recent-queries/RecentQueries';
import { TrendCard } from '../trend-card/TrendCard';
import styles from './HomePage.module.css';

export function HomePage() {
  const { user } = useAuth();
  const navigate = useNavigate();
  const [params] = useSearchParams();
  const [notice, setNotice] = useState('');
  const white = params.get('theme') === 'white';
  const themeSearch = white ? '?theme=white' : '';
  const role = user ? getUserRoleLabel(user.role) : '';
  function askQuestion(question: string) {
    const search = new URLSearchParams(themeSearch);
    search.set('conversationId', crypto.randomUUID());
    void navigate({ pathname: '/workspace', search: search.toString() }, { state: { initialQuestion: question } });
  }

  return (
    <div className={`${styles.page} ${grain.grain}`}>
      <SectionSidebar section="workspace" white={white} role={role} />
      <main className={styles.main}>
        <HomeHeader>
          <AccountControls onNotifications={() => setNotice('Уведомления пока недоступны.')} />
        </HomeHeader>
        <QueryComposer onSubmit={askQuestion} />
        <RecentQueries themeSearch={themeSearch} />
        <div className={styles.charts}>
          <HeadcountCard />
          <TrendCard />
        </div>
        <div className={styles.notice} role="status">
          {notice && (
            <><span>{notice}</span><button type="button" aria-label="Закрыть уведомление" onClick={() => setNotice('')}>×</button></>
          )}
        </div>
      </main>
    </div>
  );
}

import { useState } from 'react';
import { useNavigate, useSearchParams } from 'react-router';
import { useAuth } from '@/features/auth';
import grain from '@/shared/styles/page-grain.module.css';
import { AccountControls, SectionSidebar } from '@/widgets/app-section-layout';
import { HeadcountCard } from '../headcount-card/HeadcountCard';
import { HomeHeader } from '../home-header/HomeHeader';
import { QueryComposer } from '../query-composer/QueryComposer';
import { RecentQueries } from '../recent-queries/RecentQueries';
import { TrendCard } from '../trend-card/TrendCard';
import styles from './HomePage.module.css';

const roleLabels = new Map([
  ['ADMIN', 'Администратор'],
  ['HR', 'HR-аналитик'],
  ['MANAGER', 'Руководитель'],
  ['MEMBER', 'Участник'],
]);

export function HomePage() {
  const { user, logout } = useAuth();
  const navigate = useNavigate();
  const [params, setParams] = useSearchParams();
  const [notice, setNotice] = useState('');
  const white = params.get('theme') === 'white';
  const themeSearch = white ? '?theme=white' : '';
  const role = user ? roleLabels.get(user.role) ?? user.role : '';
  const initials = user?.name.trim().split(/\s+/u).slice(0, 2)
    .map((word) => Array.from(word)[0] ?? '').join('').toLocaleUpperCase('ru') ?? '';

  function toggleTheme() {
    const next = new URLSearchParams(params);
    next.set('theme', white ? 'paper' : 'white');
    void setParams(next, { replace: true });
  }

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
          <AccountControls
            white={white}
            initials={initials}
            onNotifications={() => setNotice('Уведомления пока недоступны.')}
            items={[
              { id: 'profile', label: 'Личный кабинет', onSelect: () => void navigate({ pathname: '/settings', search: themeSearch }) },
              { id: 'theme', label: 'Тема White', checked: white, onSelect: toggleTheme },
              { id: 'logout', label: 'Выйти', onSelect: () => void logout() },
            ]}
          />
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

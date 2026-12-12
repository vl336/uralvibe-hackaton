import { useState } from 'react';
import { useSearchParams } from 'react-router';
import { getUserRoleLabel } from '@/entities/user';
import { useAuth } from '@/features/auth';
import { Button } from '@/shared/ui/button/Button';
import { SegmentedControl } from '@/shared/ui/segmented-control/SegmentedControl';
import { AppSectionLayout } from '@/widgets/app-section-layout';
import { useDashboard } from '../../api/use-dashboard';
import { formatCount, formatRange, formatRatio } from '../../lib/format';
import { QualityBreakdown } from '../quality-breakdown/QualityBreakdown';
import { TopicRanking } from '../topic-ranking/TopicRanking';
import { UsageDetails } from '../usage-details/UsageDetails';
import styles from './UsagePage.module.css';

const periods = [
  { value: '7', label: '7 дней' },
  { value: '30', label: '30 дней' },
  { value: '90', label: '90 дней' },
] as const;

export function UsagePage() {
  const { user } = useAuth();
  const [params, setParams] = useSearchParams();
  const [notice, setNotice] = useState('');
  const days = periods.find((period) => period.value === params.get('days'))?.value ?? '30';
  const { state, reload } = useDashboard(Number(days));
  const data = state.status === 'ready' ? state.data : null;

  function changePeriod(value: string) {
    const next = new URLSearchParams(params);
    next.set('days', value);
    setParams(next, { replace: true });
  }

  return (
    <AppSectionLayout
      section="usage"
      breadcrumb="Статистика"
      white={params.get('theme') === 'white'}
      role={user ? getUserRoleLabel(user.role) : ''}
      notice={notice}
      onDismissNotice={() => setNotice('')}
      onNotifications={() => setNotice('Новых уведомлений нет.')}
    >
      <div className={styles.page} aria-busy={state.status === 'loading'}>
        <header className={styles.heading}>
          <div>
            <h1>Использование ассистента</h1>
            {data && <p>{formatRange(data.from, data.to)}</p>}
          </div>
          {state.status !== 'restricted' && (
            <div className={styles.actions}>
              <SegmentedControl
                label="Период"
                options={periods}
                value={days}
                onChange={changePeriod}
              />
              {state.status !== 'error' && (
                <Button variant="secondary" size="compact" onClick={reload} disabled={state.status === 'loading'}>
                  Обновить
                </Button>
              )}
            </div>
          )}
        </header>
        {state.status === 'loading' && <p className={styles.state} role="status">Загружаем статистику…</p>}
        {state.status === 'restricted' && (
          <p className={styles.state} role="alert">Для просмотра статистики нужен доступ ко всей компании.</p>
        )}
        {state.status === 'error' && (
          <div className={styles.state} role="alert">
            Не удалось загрузить статистику.
            <Button variant="secondary" size="compact" onClick={reload}>Повторить</Button>
          </div>
        )}
        {data && (
          <>
            <dl className={styles.highlights}>
              <div>
                <dt>Всего вопросов</dt>
                <dd>{formatCount(data.questions)}</dd>
                <dd>Включая повторные</dd>
              </div>
              <div>
                <dt>Получено ответов</dt>
                <dd>{formatCount(data.completed)}</dd>
                <dd>Запросов на уточнение · {formatCount(data.clarifications)}</dd>
              </div>
              <div>
                <dt>Ответы из кэша</dt>
                <dd>{formatCount(data.cacheHits)}</dd>
                <dd>{data.questions ? `${formatRatio(data.cacheHits / data.questions)} всех вопросов` : 'Нет вопросов'}</dd>
              </div>
            </dl>
            {data.questions > 0 ? (
              <>
                <div className={styles.charts}>
                  <TopicRanking topics={data.topics} questions={data.questions} />
                  <QualityBreakdown quality={data.quality} />
                </div>
                <UsageDetails data={data} />
              </>
            ) : (
              <p className={styles.state} role="status">
                За этот период вопросов не было. Выберите другой период или обновите статистику позже.
              </p>
            )}
          </>
        )}
      </div>
    </AppSectionLayout>
  );
}

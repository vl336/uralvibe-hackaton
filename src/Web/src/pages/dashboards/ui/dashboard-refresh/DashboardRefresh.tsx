import { useEffect, useEffectEvent, useState } from 'react';
import { ActionMenu } from '@/shared/ui/action-menu/ActionMenu';
import { Button } from '@/shared/ui/button/Button';
import styles from './DashboardRefresh.module.css';

const intervals = [
  { seconds: 0, label: 'Выключено' },
  { seconds: 30, label: '30 сек' },
  { seconds: 60, label: '1 мин' },
  { seconds: 300, label: '5 мин' },
  { seconds: 900, label: '15 мин' },
];

type Props = {
  disabled: boolean;
  refreshing: boolean;
  onRefresh: (automatic: boolean) => Promise<boolean>;
};

export function DashboardRefresh({ disabled, refreshing, onRefresh }: Props) {
  const [choice, setChoice] = useState(intervals[0]);
  const { seconds, label } = choice;

  async function refresh(automatic: boolean) {
    if (disabled) return;
    const updated = await onRefresh(automatic);
    if (!updated) setChoice(intervals[0]);
  }

  const tick = useEffectEvent(() => void refresh(true));

  useEffect(() => {
    if (!seconds || disabled) return;
    // Отсчитываем интервал заново после завершения запроса или возврата во вкладку.
    let timer: number | undefined;
    function schedule() {
      window.clearTimeout(timer);
      if (!document.hidden) timer = window.setTimeout(() => tick(), seconds * 1000);
    }
    schedule();
    document.addEventListener('visibilitychange', schedule);
    return () => {
      window.clearTimeout(timer);
      document.removeEventListener('visibilitychange', schedule);
    };
  }, [seconds, disabled]);

  return (
    <div className={styles.group} role="group" aria-label="Обновление данных">
      <Button variant="secondary" size="compact" className={styles.refresh}
        title="Обновить графики, таблицы и показатели" aria-label="Обновить данные"
        aria-busy={refreshing} disabled={disabled} onClick={() => void refresh(false)}>
        <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor"
          strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
          <path d="M21 4v6h-6M3 20v-6h6" />
          <path d="M21 10a9 9 0 0 0-16.8-2.2M3 14a9 9 0 0 0 16.8 2.2" />
        </svg>
      </Button>
      <ActionMenu compact label="Автообновление" triggerClassName={styles.interval}
        triggerContent={<span title={seconds ? 'Автообновление каждые ' + label : 'Включить автообновление'}>
          {seconds > 0 && label}
          <svg width="14" height="14" viewBox="0 0 14 14" fill="none" aria-hidden="true">
            <path d="m3.5 5.5 3.5 3.5 3.5-3.5" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" strokeLinejoin="round" />
          </svg>
        </span>}
        items={disabled ? [] : intervals.map(item => ({
          id: String(item.seconds), label: item.label, selected: item.seconds === seconds,
          hint: item.seconds === seconds ? '✓' : undefined,
          onSelect: () => setChoice(item),
        }))} />
    </div>
  );
}

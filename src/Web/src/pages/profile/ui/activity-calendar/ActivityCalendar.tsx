import { useLayoutEffect, useMemo, useRef, useState, type KeyboardEvent } from 'react';
import { SegmentedControl } from '@/shared/ui/segmented-control/SegmentedControl';
import type { PersonalUsage } from '../../api/personal-usage';
import { activityNumber, buildActivityCalendar } from '../../lib/activity-calendar';
import styles from './ActivityCalendar.module.css';

const options = [
  { value: 'requests', label: 'Запросы' },
  { value: 'tokens', label: 'Токены' },
] as const;
const keyOffsets: Record<string, number | undefined> = {
  ArrowUp: -1, ArrowDown: 1, ArrowLeft: -7, ArrowRight: 7,
};
const levels = [0, 1, 2, 3, 4];

export function ActivityCalendar({ data }: { data: PersonalUsage }) {
  const { cells, months } = useMemo(() => buildActivityCalendar(data), [data]);
  const [metric, setMetric] = useState<(typeof options)[number]['value']>('requests');
  const [selected, setSelected] = useState(cells.length - 1);
  const [hovered, setHovered] = useState<number | null>(null);
  const scroller = useRef<HTMLDivElement>(null);
  const buttons = useRef<(HTMLButtonElement | null)[]>([]);
  const maximum = Math.max(0, ...cells.map((day) => day[metric]));
  const displayedDay = cells[hovered ?? selected];

  useLayoutEffect(() => {
    const node = scroller.current;
    if (node) node.scrollLeft = node.scrollWidth;
  }, []);

  function moveFocus(event: KeyboardEvent<HTMLButtonElement>, index: number) {
    const offset = keyOffsets[event.key];
    if (offset === undefined) return;
    event.preventDefault();
    buttons.current[index + offset]?.focus();
  }

  function formatDay(day: (typeof cells)[number]) {
    return `${day.label} · Запросы: ${activityNumber.format(day.requests)} · Токены: ${activityNumber.format(day.tokens)}`;
  }

  return (
    <div className={styles.calendar}>
      <div className={styles.header}>
        <h3>Активность за последние 12 месяцев</h3>
        <SegmentedControl label="Показатель активности" options={options} value={metric} onChange={setMetric} />
      </div>
      <div className={styles.scroll} ref={scroller}>
        <div className={styles.grid} role="group" aria-label="Календарь активности" onPointerLeave={() => setHovered(null)}>
          {months.map(({ week, label }) => (
            <span className={styles.month} key={week} style={{ gridColumn: week }} aria-hidden="true">{label}</span>
          ))}
          {cells.map((day, index) => {
            const level = day[metric] === 0 ? 0 : Math.ceil(4 * Math.sqrt(day[metric] / maximum));
            return (
              <button
                type="button"
                key={day.key}
                ref={(node) => { buttons.current[index] = node; }}
                aria-label={formatDay(day)}
                aria-pressed={selected === index}
                tabIndex={selected === index ? 0 : -1}
                className={styles.cell}
                data-level={level}
                style={{ gridColumn: day.week, gridRow: day.weekday + 2 }}
                onPointerEnter={() => setHovered(index)}
                onFocus={() => { setHovered(null); setSelected(index); }}
                onClick={() => setSelected(index)}
                onKeyDown={(event) => moveFocus(event, index)}
              />
            );
          })}
        </div>
      </div>
      <div className={styles.footer}>
        <p>{displayedDay && formatDay(displayedDay)}</p>
        <div className={styles.legend} aria-label="Шкала активности от меньшей к большей">
          Меньше
          {levels.map((level) => <span key={level} data-level={level} aria-hidden="true" />)}
          Больше
        </div>
      </div>
    </div>
  );
}

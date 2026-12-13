import { useState, type KeyboardEvent } from 'react';
import { isGradeCategory } from '@/entities/analytics';
import { formatKpi, type DashboardSource, type DashboardWidget } from '@/entities/dashboard';
import { ActionMenu } from '@/shared/ui/action-menu/ActionMenu';
import { ChartRenderer, getChartViewMenuForData } from '@/shared/ui/charts';
import { columns } from '../../model/layout';
import { WidgetTable } from '../widget-table/WidgetTable';
import { WidgetPosition } from '../widget-position/WidgetPosition';
import styles from './WidgetCard.module.css';

type Props = {
  source?: DashboardSource;
  widget: DashboardWidget;
  editing: boolean;
  onChange: (widget: DashboardWidget) => void;
  onDuplicate: () => void;
  onDelete: () => void;
};

function Content({ source, chartView }: { source?: DashboardSource; chartView: DashboardWidget['chartView'] }) {
  if (!source) return <p>Данные недоступны</p>;
  if (source.kind === 'chart' && source.chartSpec) {
    return <ChartRenderer spec={source.chartSpec} rows={source.rows ?? []} chartView={chartView}
      numericCategoryOrder={isGradeCategory(source.chartSpec.categoryKey)} truncated={source.truncated ?? false}
      fitContainer hideTitle hideActions disableAnimation />;
  }
  if (source.kind === 'table') return <WidgetTable source={source} />;
  if (source.kind === 'kpi') return <div className={styles.kpi}>{formatKpi(source.value)} <small>{source.unit}</small></div>;
  return <p>Данные недоступны</p>;
}

export function WidgetCard({ widget, source, editing, onChange, onDuplicate, onDelete }: Props) {
  const [renaming, setRenaming] = useState(false);
  const [sizing, setSizing] = useState(false);
  const { w, h, x, y, title, chartView } = widget;
  const typeMenu = editing && source?.kind === 'chart' && source.chartSpec
    ? getChartViewMenuForData(
        source.chartSpec, source.rows ?? [], source.truncated ?? false, isGradeCategory(source.chartSpec.categoryKey),
        chartView, view => onChange({ ...widget, chartView: view }),
      )
    : [];

  function move(event: KeyboardEvent) {
    const dx = Number(event.key === 'ArrowRight') - Number(event.key === 'ArrowLeft');
    const dy = Number(event.key === 'ArrowDown') - Number(event.key === 'ArrowUp');
    if (!dx && !dy) return;
    event.preventDefault();
    if (event.shiftKey) {
      onChange({ ...widget, w: Math.max(2, Math.min(columns - x, w + dx)), h: Math.max(2, Math.min(24, h + dy)) });
    } else {
      onChange({ ...widget, x: Math.max(0, Math.min(columns - w, x + dx)), y: Math.max(0, y + dy) });
    }
  }

  return (
    <article className={styles.card} aria-label={title} data-kind={source?.kind}>
      <header className={styles.header}>
        {editing && <button className={styles.grip} data-drag="" onKeyDown={move}
          onClick={event => { if (!event.detail || event.currentTarget.closest('[data-stacked="true"]')) setSizing(true); }}
          aria-label={`Переместить виджет «${title}»`} title="Перетащите или используйте стрелки. Shift + стрелки меняют размер">
          <svg width="12" height="18" viewBox="0 0 12 18" fill="currentColor" aria-hidden="true">
            {[3, 9].map(cx => [3, 9, 15].map(cy => <circle key={cx + '-' + cy} cx={cx} cy={cy} r="1.5" />))}
          </svg>
        </button>}
        {editing && renaming
          ? <input autoFocus aria-label="Заголовок виджета" maxLength={160} defaultValue={title}
              onFocus={event => event.currentTarget.select()}
              onKeyDown={event => {
                if (event.key === 'Enter') event.currentTarget.blur();
                if (event.key === 'Escape') { event.currentTarget.value = title; event.currentTarget.blur(); }
              }}
              onBlur={event => {
                const value = event.currentTarget.value.trim();
                if (value) onChange({ ...widget, title: value });
                setRenaming(false);
              }} />
          : <h2 title={title} data-drag={editing ? '' : undefined} onDoubleClick={() => editing && setRenaming(true)}>{title}</h2>}
        {editing && <ActionMenu compact align="end" label={`Действия с виджетом «${title}»`} items={[
          ...typeMenu,
          { id: 'rename', label: 'Переименовать', onSelect: () => setRenaming(true) },
          { id: 'position', label: 'Размер и положение', hint: `${w} × ${h}`, onSelect: () => setSizing(true) },
          { id: 'copy', label: 'Дублировать', onSelect: onDuplicate },
          { id: 'width', label: w === columns ? 'На половину ширины' : 'На всю ширину',
            onSelect: () => onChange({ ...widget, x: 0, w: w === columns ? columns / 2 : columns }) },
          { id: 'taller', label: 'Удвоить высоту', disabled: h >= 24, onSelect: () => onChange({ ...widget, h: Math.min(h * 2, 24) }) },
          { id: 'shorter', label: 'Уменьшить высоту вдвое', disabled: h <= 2, onSelect: () => onChange({ ...widget, h: Math.ceil(h / 2) }) },
          { id: 'delete', label: 'Удалить виджет', onSelect: onDelete },
        ]} />}
      </header>
      <div className={styles.content}><Content source={source} chartView={chartView} /></div>
      {editing && sizing && <WidgetPosition widget={widget} onApply={onChange} onClose={() => setSizing(false)} />}
    </article>
  );
}

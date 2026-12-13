import { useLayoutEffect, useMemo, useRef, useState, type DragEvent } from 'react';
import { getCompactor, GridLayout, useContainerWidth, type EventCallback } from 'react-grid-layout';
import 'react-grid-layout/css/styles.css';
import type { DashboardSource, DashboardWidget } from '@/entities/dashboard';
import { appendWidget, columns, dimensions, duplicateWidget, gap, place, rowHeight, type Position } from '../../model/layout';
import { WidgetCard } from '../widget-card/WidgetCard';
import styles from './BoardGrid.module.css';

// Пока мышь нажата, показываем место сброса. Окончательную раскладку рассчитывает place.
const freeDrag = getCompactor(null, true);

type Props = {
  widgets: DashboardWidget[];
  sources: DashboardSource[];
  dragging?: DashboardSource;
  editing: boolean;
  onChange: (widgets: DashboardWidget[]) => void;
};

export function BoardGrid({ widgets, sources, dragging, editing, onChange }: Props) {
  const { width, containerRef, mounted } = useContainerWidth();
  const [target, setTarget] = useState<Position>();
  const previous = useRef(widgets.length);
  const byId = useMemo(() => new Map(sources.map(item => [item.id, item])), [sources]);
  const stacked = width < 600;
  const cell = (width + gap) / columns;
  const step = rowHeight + gap;
  const size = dimensions(dragging?.kind ?? 'chart');
  const layout = useMemo(() => widgets.map(({ id, x, y, w, h }) => ({
    i: id, x, y, w, h, minW: 2, minH: 2, maxH: 24,
  })), [widgets]);

  useLayoutEffect(() => {
    const added = widgets.length > previous.current;
    previous.current = widgets.length;
    if (!editing || !added || dragging) return;
    const last = widgets.at(-1);
    if (!last) return;
    const node = containerRef.current?.querySelector(`[data-widget="${CSS.escape(last.id)}"]`);
    node?.scrollIntoView({ block: 'nearest', inline: 'nearest' });
  }, [containerRef, dragging, editing, widgets]);

  const finish: EventCallback = (_, __, item) => {
    if (!item) return;
    const widget = widgets.find(w => w.id === item.i);
    if (!widget) return;
    const { x, y, w, h } = item;
    if (widget.x === x && widget.y === y && widget.w === w && widget.h === h) return;
    onChange(place(widgets, { ...widget, x, y, w, h }));
  };

  function locate(event: DragEvent<HTMLDivElement>) {
    const bounds = event.currentTarget.getBoundingClientRect();
    const x = Math.floor((event.clientX - bounds.left) / cell);
    const y = Math.floor((event.clientY - bounds.top) / step);
    return { x: Math.max(0, Math.min(columns - size.w, x)), y: Math.max(0, y) };
  }

  function card(widget: DashboardWidget) {
    return <WidgetCard widget={widget} editing={editing} source={byId.get(widget.sourceId)}
      onChange={next => onChange(place(widgets, next))}
      onDuplicate={() => onChange(duplicateWidget(widgets, widget))}
      onDelete={() => onChange(widgets.filter(item => item.id !== widget.id))} />;
  }

  return (
    <div className={styles.viewport} data-editing={editing}>
      <div className={styles.canvas} ref={containerRef} data-stacked={stacked}
        onDragOver={event => {
          if (!dragging || !editing) return;
          event.preventDefault();
          event.dataTransfer.dropEffect = 'copy';
          setTarget(locate(event));
        }}
        onDragLeave={event => { if (!event.currentTarget.contains(event.relatedTarget as Node | null)) setTarget(undefined); }}
        onDrop={event => {
          if (!dragging || !editing) return;
          event.preventDefault();
          onChange(appendWidget(widgets, dragging, stacked ? undefined : locate(event)));
          setTarget(undefined);
        }}>
        {!widgets.length && <div className={styles.empty}>
          <svg width="48" height="48" viewBox="0 0 48 48" stroke="currentColor" strokeWidth="1.6" fill="none" aria-hidden="true">
            <rect x="4" y="5" width="23" height="16" rx="3"/><rect x="32" y="5" width="12" height="16" rx="3"/>
            <rect x="4" y="26" width="12" height="16" rx="3"/><path d="M32 26v16M24 34h16"/>
          </svg>
          <strong>{editing && sources.length ? 'Добавьте первый виджет' : 'На дашборде пока нет виджетов'}</strong>
          {editing && <span>{sources.length
            ? 'Перетащите виджет из диалога или нажмите на миниатюру'
            : 'Попросите агента построить график, показать таблицу или рассчитать показатель.'}</span>}
        </div>}
        {mounted && Boolean(widgets.length) && (stacked
          ? <div className={styles.stack}>
              {[...widgets].sort((a, b) => a.y - b.y || a.x - b.x).map(widget => (
                <div key={widget.id} data-widget={widget.id} style={{ height: Math.max(2, widget.h) * step - gap }}>{card(widget)}</div>
              ))}
            </div>
          : <GridLayout width={width} layout={layout} compactor={freeDrag}
              gridConfig={{ cols: columns, rowHeight, margin: [gap, gap], containerPadding: [0, 0] }}
              dragConfig={{ enabled: editing, handle: '[data-drag]' }}
              resizeConfig={{ enabled: editing, handles: ['sw', 'se'] }}
              onDragStop={finish} onResizeStop={finish}>
              {widgets.map(widget => <div key={widget.id} data-widget={widget.id}>{card(widget)}</div>)}
            </GridLayout>)}
        {target && dragging && !stacked && <div className={styles.target} style={{
          left: target.x * cell, top: target.y * step, width: size.w * cell - gap, height: size.h * step - gap,
        }} />}
      </div>
    </div>
  );
}

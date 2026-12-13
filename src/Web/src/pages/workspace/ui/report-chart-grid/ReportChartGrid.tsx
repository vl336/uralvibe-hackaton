import {
  closestCenter,
  DndContext,
  DragOverlay,
  KeyboardSensor,
  PointerSensor,
  pointerWithin,
  useSensor,
  useSensors,
  type Announcements,
  type CollisionDetection,
  type DragEndEvent,
} from '@dnd-kit/core';
import { SortableContext, sortableKeyboardCoordinates } from '@dnd-kit/sortable';
import { useState } from 'react';
import type { AnalyticsChart } from '@/entities/analytics';
import type { ChartView } from '@/shared/ui/charts';
import { chartSlots, placeChart, resizeChart, type ChartLayout, type Placement } from '../../model/chart-layout';
import { ReportChartCard } from '../report-chart-card/ReportChartCard';
import styles from './ReportChartGrid.module.css';

type Props = {
  charts: readonly AnalyticsChart[];
  chartViews: Readonly<Record<string, ChartView>>;
  onChartViewChange: (id: string, view: ChartView) => void;
  fullWidthChartIds: string[];
  onLayoutChange?: (layout: ChartLayout) => void;
};

const instructions = 'Нажмите пробел, перемещайте график стрелками. Пробел закрепит позицию, Escape отменит перенос.';

export function ReportChartGrid({ charts, chartViews, onChartViewChange, fullWidthChartIds, onLayoutChange }: Props) {
  const sensors = useSensors(
    useSensor(PointerSensor, { activationConstraint: { distance: 5 } }),
    useSensor(KeyboardSensor, { coordinateGetter: sortableKeyboardCoordinates }),
  );
  const [dragging, setDragging] = useState<string>();
  const ids = charts.map((chart) => chart.id);
  const layout = { chartOrder: ids, fullWidthChartIds };
  const slots = chartSlots(layout);

  const detect: CollisionDetection = (event) => {
    const pointer = event.pointerCoordinates;
    if (!pointer) return closestCenter(event);
    const [hit] = pointerWithin(event);
    if (!hit) return [];
    const rect = event.droppableRects.get(hit.id);
    const slot = slots.get(String(hit.id));
    if (!rect || hit.id === event.active.id) return [hit];

    const y = pointer.y - rect.top;
    let placement: Placement = 'swap';
    if (y < 22) placement = 'before';
    else if (y > rect.height - 22) placement = 'after';
    else if ((slot === 'wide' || slot === 'single') && rect.width >= 516) {
      placement = pointer.x < rect.left + rect.width / 2 ? 'left' : 'right';
    }
    return [{ ...hit, data: { ...hit.data, placement } }];
  };

  function move({ active, over, collisions }: DragEndEvent) {
    setDragging(undefined);
    if (!over || !onLayoutChange || active.id === over.id) return;
    onLayoutChange(placeChart(layout, String(active.id), String(over.id), collisions?.[0]?.data?.placement ?? 'swap'));
  }

  const announcements: Announcements = {
    onDragStart: ({ active }) => `Выбран график «${charts.find((chart) => chart.id === active.id)?.chartSpec.title}».`,
    onDragOver: ({ over }) => over ? `Место ${ids.indexOf(String(over.id)) + 1} из ${ids.length}.` : undefined,
    onDragEnd: ({ over }) => over ? `График на месте ${ids.indexOf(String(over.id)) + 1}.` : 'Перемещение отменено.',
    onDragCancel: () => 'Перемещение отменено.',
  };

  return (
    <DndContext
      sensors={sensors}
      collisionDetection={detect}
      onDragStart={({ active }) => setDragging(String(active.id))}
      onDragCancel={() => setDragging(undefined)}
      onDragEnd={move}
      accessibility={{ announcements, screenReaderInstructions: { draggable: instructions } }}
    >
      <SortableContext items={ids} strategy={() => null} disabled={!onLayoutChange}>
        <div className={styles.grid} aria-label="Графики отчёта" role="group">
          {charts.map((chart) => (
            <ReportChartCard
              key={chart.id}
              chart={chart}
              chartView={chartViews[chart.id]}
              onChartViewChange={(view) => onChartViewChange(chart.id, view)}
              slot={slots.get(chart.id) ?? 'wide'}
              onResize={onLayoutChange ? () => onLayoutChange(resizeChart(layout, chart.id)) : undefined}
            />
          ))}
        </div>
      </SortableContext>
      <DragOverlay dropAnimation={null}>
        {dragging && <div className={styles.preview}>{charts.find(({ id }) => id === dragging)?.chartSpec.title}</div>}
      </DragOverlay>
    </DndContext>
  );
}

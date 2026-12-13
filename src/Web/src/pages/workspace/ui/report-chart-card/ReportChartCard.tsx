import { useDndContext } from '@dnd-kit/core';
import { useSortable } from '@dnd-kit/sortable';
import { isGradeCategory, type AnalyticsChart } from '@/entities/analytics';
import { ChartRenderer, type ChartView } from '@/shared/ui/charts';
import type { ChartSlot } from '../../model/chart-layout';
import { ChartResizeHandle } from '../chart-resize-handle/ChartResizeHandle';
import styles from './ReportChartCard.module.css';

type Props = {
  chart: AnalyticsChart;
  chartView?: ChartView;
  onChartViewChange: (view: ChartView) => void;
  slot: ChartSlot;
  onResize?: () => void;
};

export function ReportChartCard({ chart, chartView, onChartViewChange, slot, onResize }: Props) {
  const { attributes, listeners, setNodeRef, setActivatorNodeRef, isDragging, isOver } =
    useSortable({ id: chart.id, disabled: !onResize, attributes: { roleDescription: 'перемещаемый график' } });
  const { collisions } = useDndContext();
  const placement = isOver && !isDragging ? collisions?.[0]?.data?.placement ?? 'swap' : undefined;

  const title = onResize && (
    <button
      type="button"
      ref={setActivatorNodeRef}
      className={styles.handle}
      aria-label={`Переместить график «${chart.chartSpec.title}»`}
      title="Перетащите за заголовок или нажмите пробел и используйте стрелки"
      {...attributes}
      {...listeners}
    >
      <svg width="16" height="20" viewBox="0 0 16 20" fill="currentColor" aria-hidden="true" data-png-exclude="">
        <circle cx="5" cy="4" r="1.6" /><circle cx="11" cy="4" r="1.6" />
        <circle cx="5" cy="10" r="1.6" /><circle cx="11" cy="10" r="1.6" />
        <circle cx="5" cy="16" r="1.6" /><circle cx="11" cy="16" r="1.6" />
      </svg>
      <span title={chart.chartSpec.title}>{chart.chartSpec.title}</span>
    </button>
  );

  return (
    <div ref={setNodeRef} className={styles.slot} data-slot={slot} data-drop={placement}>
      <article className={styles.card} data-dragging={isDragging} aria-label={chart.chartSpec.title}>
        <ChartRenderer
          disableAnimation
          spec={chart.chartSpec}
          rows={chart.data.rows}
          titleContent={title || <span className={styles.caption} title={chart.chartSpec.title}>{chart.chartSpec.title}</span>}
          truncated={chart.data.truncated}
          numericCategoryOrder={isGradeCategory(chart.chartSpec.categoryKey)}
          chartView={chartView}
          onChartViewChange={onChartViewChange}
        />
        {chart.data.truncated && <p className={styles.note}>Показана часть данных.</p>}
        {onResize && <ChartResizeHandle slot={slot} title={chart.chartSpec.title} onResize={onResize} />}
      </article>
    </div>
  );
}

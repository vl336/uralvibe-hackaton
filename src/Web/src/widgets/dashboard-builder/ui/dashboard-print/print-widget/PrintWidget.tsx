import { isGradeCategory } from '@/entities/analytics';
import { formatKpi, type DashboardSource, type DashboardWidget } from '@/entities/dashboard';
import { ChartRenderer } from '@/shared/ui/charts';
import { PrintTable } from '../print-table/PrintTable';
import styles from './PrintWidget.module.css';

type Props = {
  widget: DashboardWidget;
  source?: DashboardSource;
  note?: string;
};

function content(widget: DashboardWidget, source?: DashboardSource) {
  if (!source) return 'Нет данных';

  switch (source.kind) {
    case 'chart':
      return source.chartSpec ? (
        <div className={styles.plot} data-print-plot={widget.chartView ?? source.chartSpec.type}>
          <ChartRenderer spec={source.chartSpec} rows={source.rows ?? []} chartView={widget.chartView}
            truncated={source.truncated ?? false} numericCategoryOrder={isGradeCategory(source.chartSpec.categoryKey)}
            hideTitle hideActions disableAnimation />
        </div>
      ) : 'Нет данных для построения графика';
    case 'table':
      return <PrintTable source={source} preview={widget} />;
    case 'kpi':
      return <strong className={styles.value}>{formatKpi(source.value)} <small>{source.unit}</small></strong>;
  }
}

export function PrintWidget({ widget, source, note }: Props) {
  return (
    <article
      className={styles.card}
      data-small={widget.h === 1}
      style={{
        gridColumn: `${widget.x + 1} / span ${widget.w}`,
        gridRow: `${widget.y + 1} / span ${widget.h}`,
      }}
    >
      <h2 className={styles.title}>{widget.title || source?.title}</h2>
      <div className={styles.content} data-print-body={widget.id} data-kind={source?.kind}>
        {content(widget, source)}
      </div>
      <span className={styles.note}>{note ?? 'Подробнее в приложении'}</span>
      {source?.truncated && <span className={styles.limit}>Источник ограничил число строк</span>}
    </article>
  );
}

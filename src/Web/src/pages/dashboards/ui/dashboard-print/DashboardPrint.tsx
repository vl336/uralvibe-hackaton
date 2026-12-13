import { createPortal } from 'react-dom';
import type { DashboardSource, DashboardWidget } from '@/entities/dashboard';
import { MarkdownText } from '@/shared/ui/markdown-text/MarkdownText';
import { printPages } from '../../lib/print-layout';
import { PrintTable } from './print-table/PrintTable';
import { PrintWidget } from './print-widget/PrintWidget';
import { useDashboardPrint } from './use-dashboard-print';
import styles from './DashboardPrint.module.css';

type Props = {
  title: string;
  widgets: DashboardWidget[];
  sources: DashboardSource[];
  onDone: () => void;
};

export function DashboardPrint({ title, widgets, sources, onDone }: Props) {
  const name = title.trim() || 'Дашборд';
  const { root, continued } = useDashboardPrint(name, onDone);
  const byId = new Map(sources.map((source) => [source.id, source]));
  const pages = printPages(widgets);

  return createPortal(
    <div ref={root} className={styles.document} data-theme="white" inert>
      {pages.map((page, index) => (
        <section className={styles.page} key={index}>
          <header className={styles.header}>
            <h1 data-long={name.length > 100}>{name}</h1>
            <strong>Metron</strong>
          </header>
          <div className={styles.grid}>
            {page.map((widget) => (
              <PrintWidget key={widget.id} widget={widget} source={byId.get(widget.sourceId)} />
            ))}
          </div>
        </section>
      ))}
      {pages.flat().map((widget) => {
        if (!continued?.has(widget.id)) return null;
        const source = byId.get(widget.sourceId);
        if (!source) return null;
        return (
          <section className={styles.appendix} key={widget.id}>
            <header className={styles.header}>
              <h2>{widget.title || source.title}</h2>
              <strong>Приложение</strong>
            </header>
            {(source.kind === 'table' || source.kind === 'chart') && <PrintTable source={source} />}
            {source.kind === 'text' && <MarkdownText content={source.text ?? ''} />}
            {source.kind === 'kpi' && <p>{source.value} {source.unit}</p>}
            {source.truncated && <p>Источник ограничил число строк.</p>}
          </section>
        );
      })}
    </div>,
    document.body,
  );
}

import { createPortal } from 'react-dom';
import type { DashboardSource, DashboardWidget } from '@/entities/dashboard';
import { planAppendices, appendixNote } from '../../lib/print-appendix';
import { printGrid } from '../../lib/print-layout';
import { PrintAppendix } from './print-appendix/PrintAppendix';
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
  const { pages, total } = printGrid(widgets);
  const appendices = planAppendices(pages, byId, continued ?? new Map());

  function note(widget: DashboardWidget) {
    const extra = continued?.get(widget.id);
    if (!extra) return;
    const appendix = appendices.get(widget.sourceId);
    if (appendix?.pages) return appendixNote(appendix);
    const source = byId.get(widget.sourceId);
    return source?.kind === 'table'
      ? `${extra.visibleRows} из ${source.rows?.length ?? 0} строк · Все данные на дашборде`
      : 'Полностью на дашборде';
  }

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
              <PrintWidget key={widget.id} widget={widget} source={byId.get(widget.sourceId)} note={note(widget)} />
            ))}
          </div>
          {total > pages.length && (
            <footer className={styles.cut}>
              В PDF вошли первые {pages.length} из {total} страниц. Остальные виджеты доступны на дашборде.
            </footer>
          )}
        </section>
      ))}
      {[...appendices.values()].map(item => (
        <PrintAppendix key={item.source.id} item={item} />
      ))}
    </div>,
    document.body,
  );
}

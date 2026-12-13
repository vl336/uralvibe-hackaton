import { formatKpi } from '@/entities/dashboard';
import { tableSlice, type Appendix } from '../../../lib/print-appendix';
import { PrintTable } from '../print-table/PrintTable';
import sheet from '../DashboardPrint.module.css';
import styles from './PrintAppendix.module.css';

export function PrintAppendix({ item }: { item: Appendix }) {
  const { title, source, pages, totalPages, groups } = item;
  const limited = pages < totalPages;

  return Array.from({ length: pages }, (_, index) => {
    const slice = groups.length ? tableSlice(item, index) : undefined;
    return (
      <section key={index} className={sheet.page}>
        <header className={sheet.header}>
          <h2 data-long={title.length > 78}>{title}</h2>
          <strong>Приложение</strong>
        </header>
        <div className={styles.body}>
          {slice && <PrintTable source={source} slice={slice} />}
          {source.kind === 'kpi' && <p>{formatKpi(source.value)} {source.unit}</p>}
        </div>
        {slice && <footer className={styles.footer}>
          <span>
            Строки {slice.offset + 1}–{slice.end} из {slice.total}
            {groups.length > 1 && <> · Группа столбцов {slice.part + 1} из {groups.length}</>}
            {source.truncated && ' · Источник ограничил выборку'}
          </span>
          {limited && <strong>{source.kind === 'table'
            ? 'Таблица сокращена. Все доступные строки можно скачать в CSV на дашборде.'
            : 'Продолжение доступно на дашборде.'}</strong>}
        </footer>}
      </section>
    );
  });
}

import { MarkdownText } from '@/shared/ui/markdown-text/MarkdownText';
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
          {source.kind === 'text' && (
            <div data-print-flow="" style={{ transform: `translateX(-${index * 100}%)` }}>
              <MarkdownText content={source.text ?? ''} compact />
            </div>
          )}
          {source.kind === 'kpi' && <p>{source.value} {source.unit}</p>}
        </div>
        <footer className={styles.footer}>
          <span>
            {slice && <>Строки {slice.offset + 1}–{slice.end} из {slice.total}</>}
            {slice && groups.length > 1 && <> · Группа столбцов {slice.part + 1} из {groups.length}</>}
            {!slice && <>Часть {index + 1} из {totalPages}</>}
            {source.truncated && ' · Источник ограничил выборку'}
          </span>
          {limited && <strong>{source.kind === 'table'
            ? 'Таблица сокращена. Все доступные строки можно скачать в CSV на дашборде.'
            : 'Продолжение доступно на дашборде.'}</strong>}
        </footer>
      </section>
    );
  });
}

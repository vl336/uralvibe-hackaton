import { useMemo, useState } from 'react';
import type { DashboardSource, DashboardWidget } from '@/entities/dashboard';
import { SourcePreview } from '../source-preview/SourcePreview';
import styles from './SourceLibrary.module.css';

const kinds = { chart: 'Графики', table: 'Таблицы', text: 'Текст', kpi: 'KPI' };
const labels = { chart: 'График', table: 'Таблица', text: 'Текст', kpi: 'Показатель' };

type Props = {
  library: DashboardSource[];
  widgets: DashboardWidget[];
  onAdd: (source: DashboardSource) => void;
  onDrag: (source?: DashboardSource) => void;
};

export function SourceLibrary({ library, widgets, onAdd, onDrag }: Props) {
  const [kind, setKind] = useState('all');
  const [search, setSearch] = useState('');
  const groups = useMemo(() => {
    const results = new Map<string, DashboardSource[]>();
    const needle = search.toLowerCase().trim();
    for (const source of library) {
      if (kind !== 'all' && kind !== source.kind) continue;
      if (needle && ![source.title, source.question, source.text].some(s => s?.toLowerCase().includes(needle))) continue;
      const group = results.get(source.resultId) ?? [];
      group.push(source);
      results.set(source.resultId, group);
    }
    return [...results.values()].reverse();
  }, [library, search, kind]);

  return <div className={styles.library}>
    <input type="search" value={search} onChange={event => setSearch(event.target.value)}
      placeholder="Поиск по диалогу" aria-label="Поиск по диалогу" />
    <div className={styles.filters}>
      {Object.entries({ all: 'Все', ...kinds }).map(([id, label]) => (
        <button key={id} aria-pressed={kind === id} onClick={() => setKind(id)}>{label}</button>
      ))}
    </div>
    <div className={styles.list} key={groups[0]?.[0].resultId}>
      {groups.map(group => <section key={group[0].resultId}>
        <h3 title={group[0].question}>{group[0].question || 'Ответ агента'}</h3>
        {group.map(source => {
          const count = widgets.filter(item => item.sourceId === source.id).length;
          return <button key={source.id} draggable className={styles.tile} onClick={() => onAdd(source)}
            data-kind={source.kind} aria-label={`Добавить виджет «${source.title}»`} title={source.title}
            onDragStart={event => {
              event.dataTransfer.effectAllowed = 'copy';
              event.dataTransfer.setData('text/plain', source.id);
              onDrag(source);
            }} onDragEnd={() => onDrag()}>
            <SourcePreview source={source} />
            <span className={styles.info}>
              <small>{labels[source.kind]} {count > 0 && <b>· На сетке {count}</b>}</small>
              <span>{source.title}</span>
            </span>
            <span className={styles.plus} aria-hidden="true">+</span>
          </button>;
        })}
      </section>)}
      {!groups.length && <p>{library.length ? 'Ничего не найдено' : 'Задайте вопрос в чате, чтобы здесь появились виджеты.'}</p>}
    </div>
  </div>;
}

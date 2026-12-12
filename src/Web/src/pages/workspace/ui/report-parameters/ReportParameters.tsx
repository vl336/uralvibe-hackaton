import { useState } from 'react';
import { Button } from '@/shared/ui/button/Button';
import { Checkbox } from '@/shared/ui/checkbox/Checkbox';
import { Select } from '@/shared/ui/select/Select';
import { allColumns, columns, departments, type ColumnId } from '../../model/demo-report';
import styles from './ReportParameters.module.css';

type Props = {
  department: string;
  visibleColumns: readonly ColumnId[];
  onDepartment: (department: string) => void;
  onColumns: (columns: ColumnId[]) => void;
};

export function ReportParameters({ department, visibleColumns, onDepartment, onColumns }: Props) {
  const [selectedDepartment, setSelectedDepartment] = useState(department);

  return (
    <aside className={styles.parameters} id="report-parameters" aria-label="Параметры отчёта">
      <form className={`${styles.card} ${styles.conditions}`} onSubmit={(event) => {
        event.preventDefault();
        onDepartment(selectedDepartment);
      }}>
        <header>
          <h2>Условия</h2>
          <button type="button" onClick={() => {
            setSelectedDepartment('');
            onDepartment('');
          }}>Сбросить</button>
        </header>
        <Select label="Подразделение" value={selectedDepartment} onChange={(event) => setSelectedDepartment(event.target.value)}>
          <option value="">Все подразделения</option>
          {departments.map(({ name }) => <option key={name}>{name}</option>)}
        </Select>
        <Select label="Статус сотрудника" defaultValue="active">
          <option value="active">Работает</option>
        </Select>
        <Select label="Дата среза" defaultValue="current">
          <option value="current">На текущую дату</option>
        </Select>
        <Button type="submit" size="compact" fullWidth>Применить</Button>
      </form>

      <section className={`${styles.card} ${styles.columns}`} aria-labelledby="report-columns-heading">
        <header>
          <h2 id="report-columns-heading">Столбцы</h2>
          <button type="button" onClick={() => onColumns(allColumns)}>Все</button>
        </header>
        <p>Поля из результата SELECT</p>
        <div className={styles.options}>
          {columns.map(({ id, label }) => (
            <Checkbox
              key={id}
              checked={visibleColumns.includes(id)}
              onChange={(event) => onColumns(event.target.checked
                ? [...visibleColumns, id]
                : visibleColumns.filter((column) => column !== id))}
            >{label}</Checkbox>
          ))}
        </div>
        <p>Скрытие столбцов не меняет данные и SQL-запрос.</p>
      </section>
    </aside>
  );
}

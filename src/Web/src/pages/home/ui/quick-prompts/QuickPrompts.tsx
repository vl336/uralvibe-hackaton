import styles from './QuickPrompts.module.css';

const prompts = [
  { label: 'Численность и структура', query: 'Покажи текущую численность и структуру персонала.' },
  { label: 'Движение сотрудников', query: 'Покажи динамику найма и увольнений за последние шесть месяцев.' },
  { label: 'По подразделениям', query: 'Покажи численность сотрудников по подразделениям.' },
  { label: 'По грейдам', query: 'Покажи распределение сотрудников по грейдам.' },
] as const;

type Props = {
  disabled: boolean;
  onSelect: (query: string) => void;
};

export function QuickPrompts({ disabled, onSelect }: Props) {
  return (
    <div className={styles.prompts} role="group" aria-label="Подсказки для запроса">
      {prompts.map(({ label, query }) => (
        <button key={label} type="button" disabled={disabled} onClick={() => onSelect(query)}>
          {label}
        </button>
      ))}
    </div>
  );
}

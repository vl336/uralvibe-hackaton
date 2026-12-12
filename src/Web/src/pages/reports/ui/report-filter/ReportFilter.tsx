import chevron from '@/shared/assets/icons/account-chevron-down.svg';
import { ActionMenu } from '@/shared/ui/action-menu/ActionMenu';
import styles from './ReportFilter.module.css';

type Props<Value extends string> = {
  label: string;
  value: Value;
  options: readonly { value: Value; label: string }[];
  onChange: (value: Value) => void;
};

export function ReportFilter<Value extends string>({ label, value, options, onChange }: Props<Value>) {
  const selected = options.find((option) => option.value === value)?.label;

  return (
    <ActionMenu
      label={`${label}: ${selected ?? ''}`}
      align="end"
      compact
      triggerClassName={styles.trigger}
      triggerContent={<><span>{selected}</span><img src={chevron} alt="" /></>}
      items={options.map((option) => ({
        id: option.value,
        label: option.label,
        selected: option.value === value,
        onSelect: () => onChange(option.value),
      }))}
    />
  );
}

import { useId } from 'react';
import styles from './SegmentedControl.module.css';

type SegmentedControlProps<Value extends string> = {
  label: string;
  name?: string;
  options: readonly { value: Value; label: string; disabled?: boolean }[];
  value: Value;
  onChange: (value: Value) => void;
  className?: string;
  disabled?: boolean;
};

export function SegmentedControl<Value extends string>({
  label,
  name,
  options,
  value,
  onChange,
  className,
  disabled = false,
}: SegmentedControlProps<Value>) {
  const groupId = useId();

  return (
    <fieldset
      aria-label={label}
      className={[styles.group, className].filter(Boolean).join(' ')}
      disabled={disabled}
    >
      {options.map((option) => (
        <label className={styles.option} key={option.value}>
          <input
            className={styles.input}
            type="radio"
            name={name ?? groupId}
            value={option.value}
            checked={option.value === value}
            disabled={option.disabled}
            onChange={() => onChange(option.value)}
          />
          <span className={styles.segment}>{option.label}</span>
        </label>
      ))}
    </fieldset>
  );
}

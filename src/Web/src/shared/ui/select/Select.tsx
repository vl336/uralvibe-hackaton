import { useId, type ComponentProps } from 'react';
import { Icon } from '../icon/Icon';
import styles from './Select.module.css';

type SelectProps = Omit<ComponentProps<'select'>, 'multiple' | 'size'> & {
  label: string;
};

export function Select({ label, className, id, children, ...props }: SelectProps) {
  const generatedId = useId();
  const fieldId = id ?? generatedId;

  return (
    <div className={[styles.field, className].filter(Boolean).join(' ')}>
      <label className={styles.label} htmlFor={fieldId}>{label}</label>
      <div className={styles.control}>
        <select {...props} className={styles.select} id={fieldId}>
          {children}
        </select>
        <Icon className={styles.icon} name="chevron-down" />
      </div>
    </div>
  );
}

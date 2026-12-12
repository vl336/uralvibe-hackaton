import type { ComponentProps, ReactNode } from 'react';
import { Icon } from '../icon/Icon';
import styles from './Checkbox.module.css';

type CheckboxProps = Omit<ComponentProps<'input'>, 'type' | 'children'> & {
  children?: ReactNode;
};

export function Checkbox({ children, className, ...props }: CheckboxProps) {
  return (
    <label className={[styles.label, className].filter(Boolean).join(' ')}>
      <span className={styles.control}>
        <input {...props} className={styles.input} type="checkbox" />
        <span className={styles.box} aria-hidden="true">
          <Icon className={styles.check} name="check" />
        </span>
      </span>
      {children}
    </label>
  );
}

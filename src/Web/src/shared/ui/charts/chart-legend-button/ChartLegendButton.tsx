import type { ReactNode } from 'react';
import styles from './ChartLegendButton.module.css';

type Props = {
  visible: boolean;
  onToggle: () => void;
  children: ReactNode;
  className?: string;
  title?: string;
};

export function ChartLegendButton({ visible, onToggle, children, className, title }: Props) {
  return (
    <button
      type="button"
      className={`${styles.button} ${className ?? ''}`}
      aria-pressed={visible}
      title={title}
      onClick={onToggle}
    >
      {children}
    </button>
  );
}

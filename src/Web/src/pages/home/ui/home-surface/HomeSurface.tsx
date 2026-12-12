import type { ReactNode } from 'react';
import styles from './HomeSurface.module.css';

type Props = {
  id: string;
  paper: string;
  className?: string;
  children: ReactNode;
};

export function HomeSurface({ id, paper, className = '', children }: Props) {
  return (
    <section className={`${styles.surface} ${className}`} aria-labelledby={id}>
      <div className={styles.paper} aria-hidden="true"><img src={paper} alt="" /></div>
      {children}
    </section>
  );
}

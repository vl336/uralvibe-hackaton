import type { ReactNode } from 'react';
import styles from './AccessSection.module.css';

export function AccessSection({ paper, children }: { paper: string; children: ReactNode }) {
  return (
    <section className={styles.card}>
      <img className={styles.paper} src={paper} alt="" />
      {children}
    </section>
  );
}

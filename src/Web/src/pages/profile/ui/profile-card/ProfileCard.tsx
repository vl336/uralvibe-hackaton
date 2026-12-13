import { useId, type ReactNode } from 'react';
import styles from './ProfileCard.module.css';

type Props = {
  title: string;
  paper?: string;
  children: ReactNode;
  className?: string;
};

export function ProfileCard({ title, paper, children, className }: Props) {
  const titleId = useId();

  return (
    <section className={[styles.card, className].filter(Boolean).join(' ')} aria-labelledby={titleId}>
      {paper && <img className={styles.paper} src={paper} alt="" />}
      <h2 id={titleId}>{title}</h2>
      {children}
    </section>
  );
}

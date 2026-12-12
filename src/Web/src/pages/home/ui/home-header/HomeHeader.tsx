import type { ReactNode } from 'react';
import collage from '../../assets/dashboard-collage.png';
import underline from '../../assets/heading-underline.svg';
import styles from './HomeHeader.module.css';

export function HomeHeader({ children }: { children: ReactNode }) {
  return (
    <header className={styles.header}>
      <div className={styles.actions}>{children}</div>
      <h1 className={styles.heading}>
        Данные о <em>команде.<img src={underline} alt="" width={264} height={15} /></em>
      </h1>
      <img className={styles.collage} src={collage} alt="" width={428} height={162} />
    </header>
  );
}

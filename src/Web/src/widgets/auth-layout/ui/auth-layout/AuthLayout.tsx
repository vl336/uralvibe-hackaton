import type { FormEventHandler, ReactNode } from 'react';
import grain from '@/shared/styles/page-grain.module.css';
import collage from './registration-collage.png';
import underline from './heading-underline.svg';
import styles from './AuthLayout.module.css';

type AuthLayoutProps = {
  title: string;
  fields: ReactNode;
  children: ReactNode;
  footer: ReactNode;
  onSubmit: FormEventHandler<HTMLFormElement>;
};

export function AuthLayout({ title, fields, children, footer, onSubmit }: AuthLayoutProps) {
  return (
    <main className={`${styles.page} ${grain.grain}`} aria-labelledby="auth-title">
      <div className={styles.brand}>
        <span className={styles.wordmark} lang="en">Metron.</span>
        <div className={styles.illustration}>
          <img className={styles.collage} src={collage} alt="" width={515} height={635} />
        </div>
      </div>
      <div className={styles.column}>
        <div className={styles.panel}>
          <span className={styles.paper} aria-hidden="true" />
          <form className={styles.form} method="post" noValidate onSubmit={onSubmit}>
            <div className={styles.heading}>
              <h1 id="auth-title">{title}</h1>
              <img src={underline} alt="" width={264} height={15} />
            </div>
            <div className={styles.fields}>{fields}</div>
            {children}
            <div className={styles.footer}>{footer}</div>
          </form>
        </div>
      </div>
    </main>
  );
}

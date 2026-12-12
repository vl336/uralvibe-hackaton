import styles from './ThemePreview.module.css';

export function ThemePreview({ theme }: { theme: 'paper' | 'white' }) {
  return (
    <span className={styles.preview} data-theme={theme} aria-hidden="true">
      <span className={styles.sidebar}>
        <i /><i /><i /><i />
      </span>
      <span className={styles.content}>
        <i />
        <span className={styles.card}><i /><i /><i /></span>
      </span>
    </span>
  );
}

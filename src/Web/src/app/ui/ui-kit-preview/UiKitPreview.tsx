import { ThemePreview } from './theme-preview/ThemePreview';
import styles from './UiKitPreview.module.css';

export default function UiKitPreview() {
  return (
    <main className={styles.page} id="ui-kit">
      <h1>Компоненты Metron</h1>
      <div className={styles.themes}>
        <ThemePreview theme="paper" />
        <ThemePreview theme="white" />
      </div>
    </main>
  );
}

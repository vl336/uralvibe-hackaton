import { IconButton } from '@/shared/ui/icon-button/IconButton';
import sparkle from './sparkle.svg';
import styles from './QueryComposer.module.css';

type QueryComposerProps = {
  onSubmit: (query: string) => void;
};

export function QueryComposer({ onSubmit }: QueryComposerProps) {
  return (
    <form
      className={styles.composer}
      onSubmit={(event) => {
        event.preventDefault();
        const query = String(new FormData(event.currentTarget).get('query') ?? '').trim();
        if (query) {
          onSubmit(query);
        }
      }}
    >
      <span className={styles.paper} aria-hidden="true" />
      <img className={styles.icon} src={sparkle} alt="" width={30} height={30} />
      <input
        className={styles.input}
        name="query"
        aria-label="Вопрос для Metron"
        placeholder="Спросите о численности, движении, структуре или грейдах…"
        required
      />
      <IconButton icon="send" type="submit" aria-label="Отправить вопрос" />
    </form>
  );
}

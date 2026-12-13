import { useRef, useState } from 'react';
import { useAuth } from '@/features/auth';
import { useVoiceDictation, VoiceButton } from '@/features/voice-input';
import { IconButton } from '@/shared/ui/icon-button/IconButton';
import { QuickPrompts } from '../quick-prompts/QuickPrompts';
import sparkle from './sparkle.svg';
import styles from './QueryComposer.module.css';

type QueryComposerProps = {
  onSubmit: (query: string) => void;
};

export function QueryComposer({ onSubmit }: QueryComposerProps) {
  const [text, setText] = useState('');
  const inputRef = useRef<HTMLInputElement>(null);
  const { getAccessToken } = useAuth();
  const dictation = useVoiceDictation(
    (phrase) => setText((draft) => (draft.trim() ? `${draft.trimEnd()} ${phrase}` : phrase)),
    getAccessToken,
  );

  return (
    <div className={styles.wrapper}>
      <form
        className={styles.composer}
        onSubmit={(event) => {
          event.preventDefault();
          const query = text.trim();
          if (query && !dictation.recording && !dictation.transcribing) {
            onSubmit(query);
          }
        }}
      >
        <span className={styles.paper} aria-hidden="true" />
        <img className={styles.icon} src={sparkle} alt="" width={30} height={30} />
        <input
          ref={inputRef}
          className={styles.input}
          name="query"
          aria-label="Вопрос для Metron"
          placeholder={dictation.transcribing ? 'Распознавание речи…' : 'Спросите о численности, движении, структуре или грейдах…'}
          value={text}
          disabled={dictation.transcribing}
          onChange={(event) => setText(event.target.value)}
          required
        />
        <VoiceButton
          className={styles.voice}
          recording={dictation.recording}
          transcribing={dictation.transcribing}
          onClick={() => void dictation.toggle()}
        />
        <IconButton
          icon="send"
          compact
          type="submit"
          aria-label="Отправить вопрос"
          aria-disabled={!text.trim() || dictation.recording || dictation.transcribing}
        />
      </form>
      {dictation.error && <div className={styles.error} role="status">{dictation.error}</div>}
      <QuickPrompts
        disabled={dictation.recording || dictation.transcribing}
        onSelect={(query) => {
          setText(query);
          inputRef.current?.focus();
        }}
      />
    </div>
  );
}

import { useState } from 'react';
import { useAuth } from '@/features/auth';
import { useVoiceDictation, VoiceButton } from '@/features/voice-input';
import { IconButton } from '@/shared/ui/icon-button/IconButton';
import sendPaper from '../../assets/send.svg';
import sendWhite from '../../assets/send-white.svg';
import styles from './ChatComposer.module.css';

type Props = {
  white: boolean;
  disabled?: boolean;
  onSend: (question: string) => void;
};

export function ChatComposer({ white, disabled = false, onSend }: Props) {
  const [text, setText] = useState('');
  const { getAccessToken } = useAuth();
  const dictation = useVoiceDictation(
    (phrase) => setText((draft) => (draft.trim() ? `${draft.trimEnd()} ${phrase}` : phrase)),
    getAccessToken,
  );

  const busy = disabled || dictation.transcribing;

  function submit() {
    const question = text.trim();
    if (!question || dictation.recording || busy) return;
    onSend(question);
    setText('');
  }

  const placeholder = disabled
    ? 'Metron формирует ответ…'
    : dictation.transcribing
      ? 'Распознавание речи…'
      : 'Задайте или уточните запрос…';

  return (
    <form className={styles.form} onSubmit={(event) => {
      event.preventDefault();
      submit();
    }}>
      <textarea
        rows={1}
        aria-label="Уточнить запрос"
        placeholder={placeholder}
        value={text}
        disabled={busy}
        onChange={(event) => setText(event.target.value)}
        onKeyDown={(event) => {
          if (event.key === 'Enter' && !event.shiftKey && !event.nativeEvent.isComposing) {
            event.preventDefault();
            submit();
          }
        }}
      />
      {dictation.error && <div className={styles.error} role="status">{dictation.error}</div>}
      <div className={styles.actions}>
        <small>Enter — отправить</small>
        <VoiceButton
          recording={dictation.recording}
          transcribing={dictation.transcribing}
          disabled={disabled}
          className={styles.voice}
          onClick={() => void dictation.toggle()}
        />
        <IconButton
          type="submit"
          icon="send"
          iconContent={<img alt="" src={white ? sendWhite : sendPaper} />}
          compact
          aria-label="Отправить сообщение"
          aria-disabled={!text.trim() || dictation.recording || busy}
        />
      </div>
    </form>
  );
}

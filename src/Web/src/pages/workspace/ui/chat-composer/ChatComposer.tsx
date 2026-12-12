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
  isStreaming: boolean;
  onSend: (question: string) => void;
  onCancel: () => void;
};

export function ChatComposer({ white, disabled = false, isStreaming, onSend, onCancel }: Props) {
  const [text, setText] = useState('');
  const { getAccessToken } = useAuth();
  const dictation = useVoiceDictation(
    (phrase) => setText((draft) => (draft.trim() ? `${draft.trimEnd()} ${phrase}` : phrase)),
    getAccessToken,
  );

  const busy = disabled || isStreaming || dictation.transcribing;

  function submit() {
    const question = text.trim();
    if (!question || dictation.recording || busy) return;
    onSend(question);
    setText('');
  }

  const placeholder = isStreaming
    ? 'Metron формирует ответ…'
    : disabled
      ? 'Загрузка диалога…'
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
      <div className={styles.footer}>
        <span className={styles.hint}>Enter — отправить</span>
        <div className={styles.actions}>
          <VoiceButton
            recording={dictation.recording}
            transcribing={dictation.transcribing}
            disabled={disabled || isStreaming}
            className={styles.voice}
            onClick={() => void dictation.toggle()}
          />
          <IconButton
            type={isStreaming ? 'button' : 'submit'}
            icon="send"
            className={styles.send}
            iconContent={isStreaming
              ? <span className={styles.stopMark} aria-hidden="true" />
              : <img alt="" src={white ? sendWhite : sendPaper} />}
            compact
            aria-label={isStreaming ? 'Остановить ответ' : 'Отправить сообщение'}
            title={isStreaming ? 'Остановить ответ' : undefined}
            aria-disabled={!isStreaming && (!text.trim() || dictation.recording || busy)}
            onClick={isStreaming ? onCancel : undefined}
          />
        </div>
      </div>
      {dictation.error && <div className={styles.error} role="status">{dictation.error}</div>}
    </form>
  );
}

import { useState } from 'react';
import { Button } from '@/shared/ui/button/Button';
import { IconButton } from '@/shared/ui/icon-button/IconButton';
import microphone from '../../assets/microphone.svg';
import stopRecording from '../../assets/stop-recording.svg';
import sendPaper from '../../assets/send.svg';
import sendWhite from '../../assets/send-white.svg';
import { useDictation } from '../../model/use-dictation';
import styles from './ChatComposer.module.css';

type Props = {
  white: boolean;
  disabled?: boolean;
  onSend: (question: string) => void;
};

export function ChatComposer({ white, disabled = false, onSend }: Props) {
  const [text, setText] = useState('');
  const dictation = useDictation((phrase) => setText((draft) => draft ? `${draft.trimEnd()} ${phrase}` : phrase));

  function submit() {
    const question = text.trim();
    if (!question || dictation.recording || disabled) return;
    onSend(question);
    setText('');
  }

  return (
    <form className={styles.form} onSubmit={(event) => {
      event.preventDefault();
      submit();
    }}>
      <textarea
        rows={1}
        aria-label="Уточнить запрос"
        placeholder={disabled ? 'Metron формирует ответ…' : 'Задайте или уточните запрос…'}
        value={text}
        disabled={disabled}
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
        <Button
          variant="secondary"
          className={styles.voice}
          aria-label={dictation.recording ? 'Остановить запись' : 'Голосовой ввод'}
          aria-pressed={dictation.recording}
          onClick={dictation.toggle}
          disabled={disabled}
        >
          <img alt="" src={dictation.recording ? stopRecording : microphone} />
        </Button>
        <IconButton
          type="submit"
          icon="send"
          iconContent={<img alt="" src={white ? sendWhite : sendPaper} />}
          compact
          aria-label="Отправить сообщение"
          aria-disabled={!text.trim() || dictation.recording || disabled}
        />
      </div>
    </form>
  );
}

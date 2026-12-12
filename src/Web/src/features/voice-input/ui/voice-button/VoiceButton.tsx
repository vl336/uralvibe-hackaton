import { Button } from '@/shared/ui/button/Button';
import microphone from './microphone.svg';
import stopRecording from './stop-recording.svg';
import styles from './VoiceButton.module.css';

type VoiceButtonProps = {
  recording: boolean;
  transcribing: boolean;
  disabled?: boolean;
  className?: string;
  onClick: () => void;
};

export function VoiceButton({
  recording,
  transcribing,
  disabled = false,
  className,
  onClick,
}: VoiceButtonProps) {
  const label = transcribing
    ? 'Распознавание речи…'
    : recording
      ? 'Остановить запись'
      : 'Голосовой ввод';

  return (
    <Button
      type="button"
      variant="secondary"
      className={className ? `${styles.button} ${className}` : styles.button}
      aria-label={label}
      aria-pressed={recording}
      title={label}
      onClick={onClick}
      disabled={disabled || transcribing}
    >
      <img alt="" src={recording ? stopRecording : microphone} />
    </Button>
  );
}

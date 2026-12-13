import { useCallback, useEffect, useRef, useState } from 'react';
import { openSpeechStream, type SpeechStreamConnection } from '../api/stream-speech';
import { startPcmStreaming, type PcmStreamingSession } from './pcm-recorder';

const MAX_RECORDING_MS = 110_000;

export function useVoiceDictation(
  currentText: string,
  onTextChange: (nextText: string) => void,
  getAccessToken: () => Promise<string | null>,
) {
  const activeRecording = useRef<PcmStreamingSession | null>(null);
  const activeStream = useRef<SpeechStreamConnection | null>(null);
  const autoStopTimer = useRef<number | null>(null);
  const isStarting = useRef(false);
  const isStopping = useRef(false);
  const mounted = useRef(true);

  const baseTextRef = useRef('');
  const finalsRef = useRef<Map<number, string>>(new Map());
  const partialRef = useRef('');
  const fallbackIndexRef = useRef(0);
  const hasErrorRef = useRef(false);

  const currentTextRef = useRef(currentText);
  const onTextChangeRef = useRef(onTextChange);
  const getTokenRef = useRef(getAccessToken);

  const [recording, setRecording] = useState(false);
  const [transcribing, setTranscribing] = useState(false);
  const [error, setError] = useState('');

  currentTextRef.current = currentText;
  onTextChangeRef.current = onTextChange;
  getTokenRef.current = getAccessToken;

  const clearTimer = useCallback(() => {
    if (autoStopTimer.current !== null) {
      window.clearTimeout(autoStopTimer.current);
      autoStopTimer.current = null;
    }
  }, []);

  const syncText = useCallback(() => {
    const composed = composeTranscript(baseTextRef.current, finalsRef.current, partialRef.current);
    onTextChangeRef.current(composed);
  }, []);

  const cleanupSession = useCallback(() => {
    clearTimer();
    activeRecording.current?.abort();
    activeRecording.current = null;
    activeStream.current?.close();
    activeStream.current = null;
  }, [clearTimer]);

  useEffect(() => {
    mounted.current = true;
    return () => {
      mounted.current = false;
      cleanupSession();
    };
  }, [cleanupSession]);

  const stopStreaming = useCallback(async () => {
    if (isStopping.current) return;
    const recorder = activeRecording.current;
    const stream = activeStream.current;
    if (!recorder && !stream) return;

    isStopping.current = true;
    clearTimer();
    activeRecording.current = null;
    setRecording(false);
    setTranscribing(true);

    try {
      await recorder?.stop();
      await stream?.end();
      if (!mounted.current) return;

      activeStream.current = null;
      if (!hasErrorRef.current && finalsRef.current.size === 0 && !partialRef.current.trim()) {
        setError('Речь не распознана. Попробуйте сказать чётче.');
      }
    } catch {
      if (mounted.current && !hasErrorRef.current) {
        setError('Не удалось завершить распознавание речи.');
      }
    } finally {
      activeStream.current = null;
      isStopping.current = false;
      if (mounted.current) {
        setTranscribing(false);
      }
    }
  }, [clearTimer]);

  const toggle = useCallback(async () => {
    if (transcribing || isStarting.current || isStopping.current) return;

    if (activeRecording.current || activeStream.current) {
      await stopStreaming();
      return;
    }

    setError('');
    hasErrorRef.current = false;
    baseTextRef.current = currentTextRef.current.trimEnd();
    finalsRef.current = new Map();
    partialRef.current = '';
    fallbackIndexRef.current = 0;

    isStarting.current = true;
    let abortedDuringStart = false;
    let stream: SpeechStreamConnection | null = null;
    let recorder: PcmStreamingSession | null = null;

    try {
      const accessToken = await getTokenRef.current();
      if (!mounted.current) return;

      stream = await openSpeechStream({
        accessToken,
        onEvent: (event) => {
          if (!mounted.current) return;

          if (event.type === 'partial') {
            partialRef.current = event.text;
            syncText();
            return;
          }

          if (event.type === 'final') {
            const index = event.index ?? fallbackIndexRef.current++;
            finalsRef.current.set(index, event.text);
            partialRef.current = '';
            syncText();
            return;
          }

          if (event.type === 'error') {
            abortedDuringStart = true;
            hasErrorRef.current = true;
            setError(event.message);
            cleanupSession();
            setRecording(false);
            setTranscribing(false);
          }
        },
        onClose: () => {
          abortedDuringStart = true;
          if (!mounted.current || isStopping.current) return;
          if (activeRecording.current) {
            activeRecording.current.abort();
            activeRecording.current = null;
            clearTimer();
            setRecording(false);
          }
          activeStream.current = null;
          if (!hasErrorRef.current) {
            hasErrorRef.current = true;
            setError('Соединение с сервисом распознавания речи прервано.');
          }
        },
      });

      if (!mounted.current || abortedDuringStart) {
        stream.close();
        return;
      }

      activeStream.current = stream;

      recorder = await startPcmStreaming((pcmChunk) => {
        stream?.sendAudio(pcmChunk);
      });

      if (!mounted.current || abortedDuringStart) {
        recorder.abort();
        stream.close();
        activeStream.current = null;
        return;
      }

      activeRecording.current = recorder;
      setRecording(true);

      autoStopTimer.current = window.setTimeout(() => {
        void stopStreaming();
      }, MAX_RECORDING_MS);
    } catch (err) {
      recorder?.abort();
      stream?.close();
      if (activeStream.current === stream) {
        activeStream.current = null;
      }
      if (mounted.current && !hasErrorRef.current) {
        setError(resolveMicrophoneError(err));
      }
    } finally {
      isStarting.current = false;
    }
  }, [cleanupSession, clearTimer, stopStreaming, syncText, transcribing]);

  return { recording, transcribing, error, toggle };
}

function composeTranscript(
  baseText: string,
  finals: ReadonlyMap<number, string>,
  partial: string,
): string {
  const finalParts = Array.from(finals.entries())
    .sort(([a], [b]) => a - b)
    .map(([, value]) => value.trim())
    .filter(Boolean);

  const partialTrimmed = partial.trim();
  const spoken = partialTrimmed
    ? [...finalParts, partialTrimmed].join(' ')
    : finalParts.join(' ');

  if (!baseText) return spoken;
  if (!spoken) return baseText;
  return `${baseText} ${spoken}`;
}

function resolveMicrophoneError(err: unknown): string {
  if (err instanceof DOMException) {
    if (err.name === 'NotAllowedError' || err.name === 'PermissionDeniedError') {
      return 'Доступ к микрофону запрещён. Разрешите его в настройках браузера.';
    }
    if (err.name === 'NotFoundError' || err.name === 'DevicesNotFoundError') {
      return 'Микрофон не найден.';
    }
  }
  if (err instanceof Error && err.message) {
    return err.message;
  }
  return 'Голосовой ввод недоступен. Проверьте доступ к микрофону.';
}

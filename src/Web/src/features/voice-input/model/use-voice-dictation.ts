import { useCallback, useEffect, useRef, useState } from 'react';
import { ApiError } from '@/shared/api';
import { recognizeSpeech } from '../api/recognize-speech';
import { startPcmRecording, type PcmRecording } from './pcm-recorder';

const MAX_RECORDING_MS = 28_000;

export function useVoiceDictation(
  onText: (text: string) => void,
  getAccessToken: () => Promise<string | null>,
) {
  const activeRecording = useRef<PcmRecording | null>(null);
  const requestController = useRef<AbortController | null>(null);
  const autoStopTimer = useRef<number | null>(null);
  const isStarting = useRef(false);
  const mounted = useRef(true);
  const onTextRef = useRef(onText);
  const getTokenRef = useRef(getAccessToken);

  const [recording, setRecording] = useState(false);
  const [transcribing, setTranscribing] = useState(false);
  const [error, setError] = useState('');

  onTextRef.current = onText;
  getTokenRef.current = getAccessToken;

  const clearTimer = useCallback(() => {
    if (autoStopTimer.current !== null) {
      window.clearTimeout(autoStopTimer.current);
      autoStopTimer.current = null;
    }
  }, []);

  useEffect(() => {
    mounted.current = true;
    return () => {
      mounted.current = false;
      clearTimer();
      activeRecording.current?.abort();
      activeRecording.current = null;
      requestController.current?.abort();
      requestController.current = null;
    };
  }, [clearTimer]);

  const stopAndTranscribe = useCallback(async () => {
    const current = activeRecording.current;
    if (!current) return;

    clearTimer();
    activeRecording.current = null;
    setRecording(false);
    setTranscribing(true);

    const controller = new AbortController();
    requestController.current = controller;

    try {
      const audio = await current.stop();
      if (!mounted.current || controller.signal.aborted) return;

      if (audio.size === 0) {
        setError('Не удалось записать звук.');
        return;
      }

      const accessToken = await getTokenRef.current();
      const text = await recognizeSpeech(audio, {
        accessToken,
        signal: controller.signal,
      });

      if (!mounted.current) return;
      if (text) {
        onTextRef.current(text);
      } else {
        setError('Речь не распознана. Попробуйте сказать чётче.');
      }
    } catch (err) {
      if (!mounted.current || controller.signal.aborted) return;
      if (err instanceof ApiError) {
        setError(err.message);
      } else {
        setError('Не удалось распознать речь.');
      }
    } finally {
      if (requestController.current === controller) {
        requestController.current = null;
      }
      if (mounted.current) {
        setTranscribing(false);
      }
    }
  }, [clearTimer]);

  const toggle = useCallback(async () => {
    if (transcribing || isStarting.current) return;

    if (activeRecording.current) {
      await stopAndTranscribe();
      return;
    }

    setError('');
    isStarting.current = true;
    try {
      const session = await startPcmRecording();
      if (!mounted.current) {
        session.abort();
        return;
      }

      activeRecording.current = session;
      setRecording(true);
      autoStopTimer.current = window.setTimeout(() => {
        void stopAndTranscribe();
      }, MAX_RECORDING_MS);
    } catch (err) {
      if (mounted.current) {
        setError(resolveMicrophoneError(err));
      }
    } finally {
      isStarting.current = false;
    }
  }, [stopAndTranscribe, transcribing]);

  return { recording, transcribing, error, toggle };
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

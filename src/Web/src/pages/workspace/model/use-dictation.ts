import { useEffect, useRef, useState } from 'react';

type Dictation = {
  lang: string;
  start: () => void;
  stop: () => void;
  abort: () => void;
  onresult: ((event: { results: ArrayLike<ArrayLike<{ transcript: string }>> }) => void) | null;
  onerror: ((event: { error: string }) => void) | null;
  onend: (() => void) | null;
};

const speechWindow = window as Window & {
  SpeechRecognition?: new () => Dictation;
  webkitSpeechRecognition?: new () => Dictation;
};

export function useDictation(onText: (text: string) => void) {
  const active = useRef<Dictation | null>(null);
  const [recording, setRecording] = useState(false);
  const [error, setError] = useState('');

  useEffect(() => () => {
    const request = active.current;
    if (request) {
      request.onend = request.onerror = request.onresult = null;
      request.abort();
      active.current = null;
    }
  }, []);

  function toggle() {
    if (active.current) {
      active.current.stop();
      return;
    }

    setError('');
    const Recognition = speechWindow.SpeechRecognition ?? speechWindow.webkitSpeechRecognition;
    if (!Recognition) {
      setError('Браузер не поддерживает голосовой ввод.');
      return;
    }

    const request = new Recognition();
    request.lang = 'ru-RU';
    request.onresult = ({ results }) => {
      const transcript = results[0]?.[0]?.transcript.trim();
      if (transcript) onText(transcript);
    };
    request.onerror = ({ error: reason }) => {
      if (reason !== 'aborted') setError('Голосовой ввод недоступен. Проверьте доступ к микрофону.');
    };
    request.onend = () => {
      active.current = null;
      setRecording(false);
    };

    try {
      request.start();
      active.current = request;
      setRecording(true);
    } catch {
      setError('Не удалось запустить голосовой ввод.');
    }
  }

  return { recording, error, toggle };
}

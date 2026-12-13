import { z } from 'zod';

const speechStreamEventSchema = z.discriminatedUnion('type', [
  z.object({
    type: z.literal('partial'),
    text: z.string(),
    index: z.number().optional(),
  }),
  z.object({
    type: z.literal('final'),
    text: z.string(),
    index: z.number().optional(),
  }),
  z.object({
    type: z.literal('error'),
    message: z.string(),
  }),
]);

export type SpeechStreamEvent = z.infer<typeof speechStreamEventSchema>;

export type SpeechStreamConnection = {
  sendAudio: (pcmChunk: ArrayBuffer) => void;
  end: () => Promise<void>;
  close: () => void;
};

type OpenSpeechStreamOptions = {
  accessToken?: string | null;
  onEvent: (event: SpeechStreamEvent) => void;
  onClose?: () => void;
};

const END_FLUSH_TIMEOUT_MS = 4_000;

export function openSpeechStream(options: OpenSpeechStreamOptions): Promise<SpeechStreamConnection> {
  const protocol = window.location.protocol === 'https:' ? 'wss:' : 'ws:';
  const url = new URL('/api/speech/stream', `${protocol}//${window.location.host}`);
  if (options.accessToken) {
    url.searchParams.set('access_token', options.accessToken);
  }

  return new Promise((resolve, reject) => {
    const socket = new WebSocket(url.toString());
    socket.binaryType = 'arraybuffer';

    let opened = false;
    let settled = false;
    let resolveEnd: (() => void) | null = null;
    let endTimer: number | null = null;

    const finishEnd = () => {
      if (endTimer !== null) {
        window.clearTimeout(endTimer);
        endTimer = null;
      }
      if (resolveEnd) {
        const cb = resolveEnd;
        resolveEnd = null;
        cb();
      }
    };

    socket.onopen = () => {
      opened = true;
      settled = true;
      resolve({
        sendAudio(pcmChunk: ArrayBuffer) {
          if (socket.readyState === WebSocket.OPEN) {
            socket.send(pcmChunk);
          }
        },
        end() {
          if (socket.readyState !== WebSocket.OPEN) {
            return Promise.resolve();
          }

          return new Promise<void>((done) => {
            resolveEnd = done;
            endTimer = window.setTimeout(() => {
              if (socket.readyState === WebSocket.OPEN) {
                socket.close();
              }
              finishEnd();
            }, END_FLUSH_TIMEOUT_MS);

            socket.send(JSON.stringify({ type: 'end' }));
          });
        },
        close() {
          finishEnd();
          if (socket.readyState === WebSocket.OPEN || socket.readyState === WebSocket.CONNECTING) {
            socket.close();
          }
        },
      });
    };

    socket.onmessage = (messageEvent) => {
      if (typeof messageEvent.data !== 'string') return;
      try {
        const parsed = speechStreamEventSchema.safeParse(JSON.parse(messageEvent.data));
        if (parsed.success) {
          options.onEvent(parsed.data);
        }
      } catch {
        // Игнорируем некорректные сервисные фреймы.
      }
    };

    socket.onerror = () => {
      if (!settled) {
        settled = true;
        reject(new Error('Не удалось подключиться к потоковому распознаванию речи.'));
      }
    };

    socket.onclose = () => {
      finishEnd();
      if (!opened && !settled) {
        settled = true;
        reject(new Error('Соединение с сервисом распознавания речи закрыто.'));
        return;
      }
      options.onClose?.();
    };
  });
}

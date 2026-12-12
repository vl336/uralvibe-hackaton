import { parseErrorResponse } from './http-client';

export type RawSseEvent = {
  event: string;
  data: string;
};

type StreamSseOptions = {
  body?: unknown;
  accessToken?: string | null;
  signal?: AbortSignal;
  onEvent: (event: RawSseEvent) => void;
};

function dispatchSseBlock(block: string, onEvent: (event: RawSseEvent) => void) {
  const lines = block.split(/\r?\n/);
  let eventName = 'message';
  const dataLines: string[] = [];

  for (const line of lines) {
    if (!line || line.startsWith(':')) {
      continue;
    }
    if (line.startsWith('event:')) {
      eventName = line.slice(6).trim();
    } else if (line.startsWith('data:')) {
      dataLines.push(line.startsWith('data: ') ? line.slice(6) : line.slice(5));
    }
  }

  if (dataLines.length > 0) {
    onEvent({ event: eventName, data: dataLines.join('\n') });
  }
}

export async function streamSse(url: string, options: StreamSseOptions): Promise<void> {
  const headers = new Headers();
  headers.set('Accept', 'text/event-stream');
  if (options.body !== undefined) {
    headers.set('Content-Type', 'application/json');
  }
  if (options.accessToken) {
    headers.set('Authorization', `Bearer ${options.accessToken}`);
  }

  const response = await fetch(url, {
    method: 'POST',
    headers,
    body: options.body !== undefined ? JSON.stringify(options.body) : undefined,
    credentials: 'include',
    signal: options.signal,
  });

  if (!response.ok) {
    throw await parseErrorResponse(response);
  }

  if (!response.body) {
    throw new Error('Сервер не вернул поток данных.');
  }

  const reader = response.body.getReader();
  const decoder = new TextDecoder('utf-8');
  let buffer = '';

  try {
    while (true) {
      const { value, done } = await reader.read();
      if (done) {
        break;
      }

      buffer += decoder.decode(value, { stream: true });
      const blocks = buffer.split(/\r?\n\r?\n/);
      buffer = blocks.pop() ?? '';

      for (const block of blocks) {
        if (block.trim()) {
          dispatchSseBlock(block, options.onEvent);
        }
      }
    }

    buffer += decoder.decode();
    if (buffer.trim()) {
      dispatchSseBlock(buffer, options.onEvent);
    }
  } finally {
    reader.releaseLock();
  }
}

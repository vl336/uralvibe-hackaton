import { z } from 'zod';
import { parseErrorResponse } from '@/shared/api';

const recognizeSpeechResponseSchema = z.object({
  text: z.string(),
});

export async function recognizeSpeech(
  audio: Blob,
  options: { accessToken?: string | null; signal?: AbortSignal } = {},
): Promise<string> {
  const body = new FormData();
  body.append('audio', audio, 'voice.pcm');

  const headers = new Headers();
  headers.set('Accept', 'application/json');
  if (options.accessToken) {
    headers.set('Authorization', `Bearer ${options.accessToken}`);
  }

  const response = await fetch('/api/speech/recognize', {
    method: 'POST',
    headers,
    body,
    credentials: 'include',
    signal: options.signal,
  });

  if (!response.ok) {
    throw await parseErrorResponse(response);
  }

  const data: unknown = await response.json();
  return recognizeSpeechResponseSchema.parse(data).text.trim();
}

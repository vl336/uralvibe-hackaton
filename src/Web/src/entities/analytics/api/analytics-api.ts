import { z } from 'zod';
import { requestJson, requestVoid, streamSse } from '@/shared/api';
import {
  completedResponseSchema,
  conversationResponseSchema,
  conversationSummarySchema,
  streamErrorEventSchema,
  textDeltaEventSchema,
  toolCompletedEventSchema,
  toolStartedEventSchema,
  type AnalyticsStreamCallbacks,
  type ConversationHistory,
  type ConversationSummary,
} from '../model/types';

const conversationSummaryListSchema = z.array(conversationSummarySchema);

export async function listConversations(
  accessToken: string,
  options: { offset?: number; limit?: number; archived?: boolean; search?: string; signal?: AbortSignal } = {},
): Promise<ConversationSummary[]> {
  const params = new URLSearchParams();
  if (options.archived) params.set('archived', 'true');
  if (options.search?.trim()) params.set('search', options.search.trim());
  if (options.offset !== undefined) params.set('offset', String(options.offset));
  if (options.limit !== undefined) params.set('limit', String(options.limit));
  const query = params.toString();
  const url = query
    ? `/api/analytics-agent/conversations?${query}`
    : '/api/analytics-agent/conversations';

  return requestJson(url, {
    accessToken,
    signal: options.signal,
    schema: conversationSummaryListSchema,
  });
}

export async function getConversation(
  conversationId: string,
  accessToken: string,
  options: { beforePosition?: number; limit?: number; signal?: AbortSignal } = {},
): Promise<ConversationHistory> {
  const params = new URLSearchParams();
  if (options.beforePosition !== undefined) {
    params.set('beforePosition', String(options.beforePosition));
  }
  if (options.limit !== undefined) params.set('limit', String(options.limit));
  const query = params.toString();
  const url = query
    ? `/api/analytics-agent/conversations/${conversationId}?${query}`
    : `/api/analytics-agent/conversations/${conversationId}`;

  return requestJson(url, {
    accessToken,
    signal: options.signal,
    schema: conversationResponseSchema,
  });
}

export function renameConversation(conversationId: string, title: string, accessToken: string): Promise<void> {
  return requestVoid(`/api/analytics-agent/conversations/${encodeURIComponent(conversationId)}`, {
    method: 'PATCH',
    body: { title },
    accessToken,
  });
}

export function setConversationArchived(conversationId: string, archived: boolean, accessToken: string): Promise<void> {
  return requestVoid(`/api/analytics-agent/conversations/${encodeURIComponent(conversationId)}/archive`, {
    method: archived ? 'PUT' : 'DELETE',
    accessToken,
  });
}

export function deleteConversation(conversationId: string, accessToken: string): Promise<void> {
  return requestVoid(`/api/analytics-agent/conversations/${encodeURIComponent(conversationId)}`, {
    method: 'DELETE',
    accessToken,
  });
}

export async function streamAnalyticsChat(
  payload: { question: string; conversationId?: string | null },
  options: {
    accessToken: string;
    signal?: AbortSignal;
    callbacks: AnalyticsStreamCallbacks;
  },
): Promise<void> {
  await streamSse('/api/analytics-agent/chat', {
    body: payload,
    accessToken: options.accessToken,
    signal: options.signal,
    onEvent: ({ event, data }) => {
      if (options.signal?.aborted) return;
      let parsedJson: unknown;
      try {
        parsedJson = JSON.parse(data);
      } catch {
        return;
      }

      if (event === 'text_delta') {
        const parsed = textDeltaEventSchema.safeParse(parsedJson);
        if (parsed.success) {
          options.callbacks.onTextDelta?.(parsed.data.text);
        }
      } else if (event === 'tool_started') {
        const parsed = toolStartedEventSchema.safeParse(parsedJson);
        if (parsed.success) {
          options.callbacks.onToolStarted?.(parsed.data);
        }
      } else if (event === 'tool_completed') {
        const parsed = toolCompletedEventSchema.safeParse(parsedJson);
        if (parsed.success) {
          options.callbacks.onToolCompleted?.(parsed.data);
        }
      } else if (event === 'completed') {
        const result = completedResponseSchema.parse(parsedJson);
        options.callbacks.onCompleted?.(result);
      } else if (event === 'error') {
        const err = streamErrorEventSchema.parse(parsedJson);
        options.callbacks.onError?.(err);
      }
    },
  });
}

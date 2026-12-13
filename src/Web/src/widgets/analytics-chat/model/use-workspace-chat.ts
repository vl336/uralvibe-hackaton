import { useCallback, useEffect, useLayoutEffect, useRef, useState } from 'react';
import {
  getConversation,
  streamAnalyticsChat,
  streamingText,
  visibleAnswer,
  type ChatMessage,
  type CompletedAnalyticsResult,
  type ConversationEntry,
  type ConversationHistory,
} from '@/entities/analytics';
import { useAuth } from '@/features/auth';
import { ApiError } from '@/shared/api';

type Options = {
  conversationId: string;
  onHistory: (history: ConversationHistory, signal: AbortSignal) => Promise<void>;
  onCompleted: (result: CompletedAnalyticsResult, signal: AbortSignal) => Promise<void>;
  onNotice: (message: string) => void;
};

function assistantMessage(result: CompletedAnalyticsResult | ConversationEntry): ChatMessage {
  return {
    id: result.resultId,
    role: 'assistant',
    text: visibleAnswer(result.answer, result.charts),
    needsClarification: result.needsClarification,
    clarificationOptions: result.clarificationOptions,
    resultId: result.resultId,
    executedSql: result.executedSql,
    charts: result.charts,
    suggestedReportTitle: result.suggestedReportTitle,
    reportId: result.reportId,
    createdAt: 'createdAt' in result ? result.createdAt : undefined,
  };
}

export function useWorkspaceChat({ conversationId, onHistory, onCompleted, onNotice }: Options) {
  const { getAccessToken } = useAuth();
  const [messages, setMessages] = useState<ChatMessage[]>([]);
  const [pendingQuestion, setPendingQuestion] = useState<ChatMessage | null>(null);
  const [isStreaming, setIsStreaming] = useState(false);
  const [streamingAnswer, setStreamingAnswer] = useState('');
  const [activeTool, setActiveTool] = useState<string | null>(null);
  const [loadingHistory, setLoadingHistory] = useState(false);
  const streamRef = useRef<AbortController | null>(null);
  const completed = useRef(onCompleted);

  // Пока агент отвечал, пользователь мог сохранить отчёт вместе с дашбордом.
  useLayoutEffect(() => {
    completed.current = onCompleted;
  }, [onCompleted]);

  const loadHistory = useCallback(async (targetId: string, signal: AbortSignal) => {
    setLoadingHistory(true);
    try {
      const token = await getAccessToken();
      if (!token || signal.aborted) return;
      const history = await getConversation(targetId, token, { limit: 50, signal });
      if (signal.aborted) return;
      setMessages(history.items.flatMap<ChatMessage>((item) => [
        { id: `${item.position}-q`, role: 'user', text: item.question, createdAt: item.createdAt },
        assistantMessage(item),
      ]));
      await onHistory(history, signal);
    } catch (err) {
      if (signal.aborted) return;
      if (err instanceof ApiError && err.status === 404) {
        setMessages([]);
      } else {
        onNotice(err instanceof ApiError ? err.message : 'Не удалось загрузить историю диалога.');
      }
    } finally {
      if (!signal.aborted) setLoadingHistory(false);
    }
  }, [getAccessToken, onHistory, onNotice]);

  const cancelStream = useCallback(() => {
    streamRef.current?.abort();
    streamRef.current = null;
    setPendingQuestion(null);
    setIsStreaming(false);
    setStreamingAnswer('');
    setActiveTool(null);
    setLoadingHistory(false);
  }, []);

  useEffect(() => () => streamRef.current?.abort(), []);

  const resetChat = useCallback(() => {
    cancelStream();
    setMessages([]);
  }, [cancelStream]);

  const sendMessage = useCallback(async (question: string, targetId = conversationId) => {
    const trimmed = question.trim();
    if (!trimmed || loadingHistory || streamRef.current) return;

    const controller = new AbortController();
    const { signal } = controller;
    streamRef.current = controller;
    const userMessage: ChatMessage = { id: crypto.randomUUID(), role: 'user', text: trimmed };
    setPendingQuestion(userMessage);
    setIsStreaming(true);
    onNotice('');

    const response: { result?: CompletedAnalyticsResult } = {};
    try {
      const token = await getAccessToken();
      if (signal.aborted) return;
      if (!token) {
        onNotice('Сессия истекла. Выполните вход повторно.');
        return;
      }
      await streamAnalyticsChat(
        { question: trimmed, conversationId: targetId },
        {
          accessToken: token,
          signal,
          callbacks: {
            onTextDelta: (text) => setStreamingAnswer((prev) => prev + text),
            onToolStarted: ({ name }) => setActiveTool(name),
            onToolCompleted: () => setActiveTool(null),
            onCompleted: (result) => { response.result = result; },
            onError: ({ message, statusCode }) => { throw new ApiError(message, { status: statusCode }); },
          },
        },
      );
      if (signal.aborted) return;
      const { result } = response;
      if (!result) throw new Error('Поток завершился без ответа.');
      setPendingQuestion(null);
      setMessages((prev) => [...prev, userMessage, assistantMessage(result)]);
      await completed.current(result, signal);
    } catch (err) {
      if (signal.aborted) return;
      if (response.result) {
        onNotice('Не удалось показать результат. Обновите отчёт.');
      } else if (err instanceof ApiError && err.status !== 409) {
        const text = err.status === 403 && /403|доступ к аналитике закрыт/i.test(err.message)
          ? 'Нет доступа к запрошенным данным. Проверьте права и область запроса.'
          : err.message;
        const failure: ChatMessage = { id: crypto.randomUUID(), role: 'assistant', text, failed: true };
        setPendingQuestion(null);
        setMessages(prev => [...prev, userMessage, failure]);
      } else {
        setPendingQuestion(null);
        onNotice(err instanceof ApiError
          ? 'Диалог изменился. Проверьте последние сообщения.'
          : 'Связь прервалась. Проверьте историю диалога перед повторной отправкой.');
        await loadHistory(targetId, signal);
      }
    } finally {
      if (streamRef.current === controller) cancelStream();
    }
  }, [cancelStream, conversationId, getAccessToken, loadHistory, loadingHistory, onNotice]);

  return {
    messages: pendingQuestion ? [...messages, pendingQuestion] : messages,
    isStreaming,
    streamingAnswer: streamingText(streamingAnswer),
    activeTool,
    loadingHistory,
    loadHistory,
    resetChat,
    sendMessage,
    cancelStream,
  };
}

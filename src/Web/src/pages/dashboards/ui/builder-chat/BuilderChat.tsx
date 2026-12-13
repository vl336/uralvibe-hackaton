import { useCallback, useEffect } from 'react';
import type { CompletedAnalyticsResult } from '@/entities/analytics';
import { ChatPanel, useWorkspaceChat } from '@/widgets/analytics-chat';
import type { DashboardChatProps } from '@/widgets/dashboard-builder';

export function BuilderChat({ conversationId, white, onClose, onReload, onNotice }: DashboardChatProps) {
  const completed = useCallback(async (result: CompletedAnalyticsResult, signal: AbortSignal) => {
    if (result.needsClarification) return;
    await onReload(signal);
    if (!signal.aborted) onNotice('Библиотека виджетов обновлена.');
  }, [onReload, onNotice]);

  const chat = useWorkspaceChat({ conversationId, onCompleted: completed, onNotice });
  const { loadHistory } = chat;

  useEffect(() => {
    const controller = new AbortController();
    void loadHistory(conversationId, controller.signal);
    return () => controller.abort();
  }, [conversationId, loadHistory]);

  return <ChatPanel title="Продолжить диалог" white={white} messages={chat.messages}
    isStreaming={chat.isStreaming} streamingAnswer={chat.streamingAnswer} activeTool={chat.activeTool}
    loadingHistory={chat.loadingHistory} hasSql={false} onSend={text => void chat.sendMessage(text)}
    onCancel={chat.cancelStream} onClose={onClose} />;
}

import { useState } from 'react';
import { demoMessages, reportTitle, type Message } from './demo-report';

export type WorkspaceConversation = {
  id: string;
  title: string;
  updatedLabel: string;
  messages: readonly Message[];
  hasResult: boolean;
};

const defaultTitle = 'Новый диалог';

const demos: readonly [WorkspaceConversation, ...WorkspaceConversation[]] = [
  { id: 'headcount', title: reportTitle, updatedLabel: 'Сегодня, 14:26', messages: demoMessages, hasResult: true },
  {
    id: 'turnover', title: 'Текучесть по подразделениям', updatedLabel: 'Вчера', hasResult: false,
    messages: [{ role: 'user', text: 'Покажи текучесть по подразделениям.' }],
  },
  {
    id: 'grades', title: 'Распределение по грейдам', updatedLabel: 'Вчера', hasResult: false,
    messages: [{ role: 'user', text: 'Покажи распределение сотрудников по грейдам.' }],
  },
];

const currentTime = new Intl.DateTimeFormat('ru', { hour: '2-digit', minute: '2-digit' });

export function useWorkspaceConversations() {
  const [conversations, setConversations] = useState<readonly WorkspaceConversation[]>(demos);
  const [activeId, setActiveId] = useState(demos[0].id);
  const active = conversations.find(({ id }) => id === activeId) ?? demos[0];

  function createConversation() {
    const id = crypto.randomUUID();
    setConversations((current) => [{
      id, title: defaultTitle, updatedLabel: `Сегодня, ${currentTime.format(new Date())}`, messages: [], hasResult: false,
    }, ...current]);
    setActiveId(id);
  }

  function sendMessage(text: string) {
    const updatedLabel = `Сегодня, ${currentTime.format(new Date())}`;
    setConversations((current) => {
      const selected = current.find(({ id }) => id === activeId);
      if (!selected) return current;

      const updated: WorkspaceConversation = {
        ...selected,
        title: selected.messages.length === 0 ? text : selected.title,
        updatedLabel,
        messages: [...selected.messages, { role: 'user', text }, {
          role: 'assistant',
          text: selected.hasResult
            ? 'Это демоверсия. Можно изменить выборку в параметрах отчёта.'
            : 'Это демоверсия. Запрос сохранён в текущем диалоге.',
        }],
      };
      return [updated, ...current.filter(({ id }) => id !== activeId)];
    });
  }

  function resetConversation() {
    const original = demos.find(({ id }) => id === activeId);
    setConversations((current) => current.map((conversation) =>
      conversation.id === activeId
        ? original ?? { ...conversation, title: defaultTitle, messages: [] }
        : conversation,
    ));
  }

  return { conversations, active, selectConversation: setActiveId, createConversation, sendMessage, resetConversation };
}

namespace HrAssistant.Features.Conversations.Exceptions;

public sealed class ConversationAccessDeniedException(string conversationId)
    : Exception($"Доступ к диалогу {conversationId} запрещён.");

public sealed class ConversationNotFoundException(string conversationId)
    : Exception($"Диалог {conversationId} не найден.");

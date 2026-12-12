using HrAssistant.Features.Conversations.Contracts;
using HrAssistant.Features.Conversations.Services;

namespace HrAssistant.Features.Conversations;

internal static class DependencyInjection
{
    internal static IServiceCollection AddConversations(this IServiceCollection services) =>
        services.AddScoped<IConversationService, ConversationService>();
}

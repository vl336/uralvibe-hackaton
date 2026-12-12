using HrAssistant.Features.Common.Contracts;

namespace HrAssistant.Features.Usage.Contracts;

internal interface IQuestionTopicClassifier
{
    string Classify(string question, IReadOnlyList<ConversationTurn> history);
}

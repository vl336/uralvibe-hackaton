namespace HrAssistant.Features.Common.Contracts;

public interface ITypicalQuestions
{
    string? FindId(string question);
    bool IsStandalone(string? questionId);
}

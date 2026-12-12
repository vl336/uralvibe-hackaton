namespace HrAssistant.Features.IdentityAccess.Exceptions;

internal sealed class ApplicationDatabaseNotConfiguredException()
    : Exception("Не настроена база приложения. Задайте ConnectionStrings__Application.");

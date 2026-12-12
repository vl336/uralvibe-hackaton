namespace HrAssistant.Features.AnalyticsAgent.Constants;

internal static class SqlInstructions
{
    public const string Sqlite =
        """
        query_analytics принимает одну метрику metric_id, группировки group_by, фильтры filters, start_date, end_date и top.
        SQL, соединения, область доступа и численность каждой группы определяет сервер. Никогда не передавай SQL.
        Для текущего снимка обе даты null. Для одного среза передай end_date, для периода обе даты включительно.
        Для помесячных снимков группируй по report_date, для конца каждого года по year. Для движения используй month или year.
        Фильтр — объект {"field":"enterprise","value":"полное название в именительном падеже"}. Группировка — массив ID.
        Для org-уровней используй division, enterprise, shop, unit. Для всей компании не добавляй фильтр организации.
        organization_type, personnel_category, grade, sex, education принимают коды. Для высшего образования — higher_education.
        Фильтры age_above и age_below принимают число полных лет строкой. Для доли группируй по интересующему разрезу.
        Отдельные оклады, идентификаторы и персональные данные недоступны. Каждая группа должна включать минимум 5 человек.
        """;
}

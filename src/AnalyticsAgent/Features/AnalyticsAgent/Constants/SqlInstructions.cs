namespace HrAssistant.Features.AnalyticsAgent.Constants;

internal static class SqlInstructions
{
    public const string Sqlite =
        """
        query_analytics принимает одну метрику metric_id, группировки group_by, фильтры filters, start_date, end_date и top.
        SQL, соединения, область доступа и численность каждой группы определяет сервер. Никогда не передавай SQL.
        Для текущего снимка обе даты null. Для одного среза передай end_date, для периода обе даты включительно.
        Для диапазона лет используй 1 января первого и 31 декабря последнего года. Не спрашивай, какой один год выбрать.
        Для помесячных снимков группируй по report_date, для конца каждого года по year. Для движения используй month или year.
        Фильтр — объект {"field":"enterprise","value":"полное название в именительном падеже"}. Группировка — массив ID.
        Для оргструктуры используй division, enterprise, shop, unit. Участки — фильтр organization_level со значением "4".
        Для созданных за год подразделений группируй headcount по organization_unit, organization_level, organization_valid_from,
        фильтруй organization_valid_from по году создания. Даты среза при этом задают дату расчёта численности.
        organization_type, personnel_category, grade, sex, education принимают коды. Для высшего образования — higher_education.
        Фильтры age_above и age_below принимают возраст строкой. Для доли группируй по нужному разрезу без фильтра по нему.
        Отдельные оклады, идентификаторы и персональные данные недоступны. Каждая группа должна включать минимум 5 человек.
        Для обезличенного списка сотрудников используй get_employee_list. Без выбранных полей передай fields=[].
        """;
}

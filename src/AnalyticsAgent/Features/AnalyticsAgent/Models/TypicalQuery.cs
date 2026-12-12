using System.Text.Json.Serialization;

namespace HrAssistant.Features.AnalyticsAgent.Models;

[JsonConverter(typeof(JsonStringEnumConverter<WorkforceMeasure>))]
internal enum WorkforceMeasure { Headcount, AverageMonthlyHeadcount, HeadcountShare, AverageAge }

[JsonConverter(typeof(JsonStringEnumConverter<MovementMeasure>))]
internal enum MovementMeasure { HireCount, TerminationCount, TransferCount, PromotedEmployeeCount, TerminationReasonShare }

[JsonConverter(typeof(JsonStringEnumConverter<PayMeasure>))]
internal enum PayMeasure { AverageSalary, MonthlySalaryFund }

[JsonConverter(typeof(JsonStringEnumConverter<VacancyMeasure>))]
internal enum VacancyMeasure { OpenVacancyCount, ClosedVacancyCount, AverageVacancyCloseDays, ClosedVacancySourceShare }

[JsonConverter(typeof(JsonStringEnumConverter<WorkforceBreakdown>))]
internal enum WorkforceBreakdown { Total, Monthly, YearEnds, PersonnelCategory, Grade, Units }

[JsonConverter(typeof(JsonStringEnumConverter<TypicalFilterField>))]
internal enum TypicalFilterField { Enterprise, Division, Shop, Unit, OrganizationType, Sex, PersonnelCategory, Education, AgeAbove, Grade, Position, EmploymentType }

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record TypicalFilter(TypicalFilterField Field, string Value);

[JsonConverter(typeof(JsonStringEnumConverter<TypicalPresentation>))]
internal enum TypicalPresentation { Auto, Table, Chart, Continue }

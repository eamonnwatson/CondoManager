namespace CondoScope.Application.MonthlyStatus;

public record OwnerMonthlyStatusDto(string UnitNumber, string OwnerName, IReadOnlyList<MonthlyPaymentStatus?> MonthStatuses);

using CondoScope.Application.FeeCharges;
using CondoScope.Domain.Enums;

namespace CondoScope.Application.RecurringFees;

/// <param name="UnitId">Null means every unit.</param>
/// <param name="NextChargeDate">Null means the fee has ended.</param>
public record RecurringFeeDto(
    string Id,
    string Description,
    decimal Amount,
    ChargeCategory Category,
    RecurrenceFrequency Frequency,
    DateOnly StartDate,
    DateOnly? EndDate,
    string? UnitId,
    string? UnitNumber,
    DateOnly? NextChargeDate,
    bool HasPosted)
{
    public bool IsEnded => NextChargeDate is null;

    /// <summary>Charges posted early that ending on the last day would take back. Matches what IRecurringFeeRepository removes.</summary>
    public IEnumerable<FeeChargeDto> UpcomingChargesAfter(DateOnly lastDay, DateOnly today, IEnumerable<FeeChargeDto> charges) =>
        charges.Where(c => c.RecurringFeeId == Id && c.DueDate > lastDay && c.DueDate > today).OrderBy(c => c.DueDate);
}

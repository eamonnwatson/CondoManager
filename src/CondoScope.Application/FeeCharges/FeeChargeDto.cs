using CondoScope.Application.Units;
using CondoScope.Domain.Enums;

namespace CondoScope.Application.FeeCharges;

/// <param name="RecurringFeeId">Set when a recurring fee posted this charge.</param>
public record FeeChargeDto(string Id, DateOnly DueDate, string Description, decimal Amount, ChargeCategory Category, ChargeScope Scope, IEnumerable<UnitDto> Units, string? RecurringFeeId = null);

namespace CondoScope.Application.Units;

public record UnitDto(string UnitId, string UnitNumber, string Address, string CurrentOwnerId, string CurrentOwnerName, bool IsActive = true);
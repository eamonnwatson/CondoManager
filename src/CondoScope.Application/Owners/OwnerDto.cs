namespace CondoScope.Application.Owners;

public record OwnerDto(string Id, string UnitNumber, string Name, string Address, string Email, string PhoneNumber, DateOnly? EndDate = null, string? UnitId = null);
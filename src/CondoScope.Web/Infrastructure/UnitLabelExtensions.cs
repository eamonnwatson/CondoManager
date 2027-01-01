using CondoScope.Application.Units.Queries.GetUnitAccounts;
using CondoScope.Application.Units;

namespace CondoScope.Web.Infrastructure;

public static class UnitLabelExtensions
{
    /// <summary>The unit number and owner, so a unit list shows whose unit is being picked.</summary>
    public static string PickerLabel(this UnitDto unit) =>
        string.IsNullOrWhiteSpace(unit.CurrentOwnerName) ? unit.UnitNumber : $"{unit.UnitNumber} ({unit.CurrentOwnerName})";

    /// <summary>For picking between a unit's present and past owners.</summary>
    public static string AccountLabel(this UnitAccountDto account)
    {
        if (account.To is not { } to)
            return $"{account.OwnerName} (current)";

        var money = account.Balance > 0 ? $"owes {account.Balance:C2}"
            : account.Balance < 0 ? $"credit {-account.Balance:C2}"
            : "settled";
        return $"{account.OwnerName} (until {to:yyyy-MM-dd}, {money})";
    }
}

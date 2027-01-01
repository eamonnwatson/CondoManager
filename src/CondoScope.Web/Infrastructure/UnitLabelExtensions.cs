using CondoScope.Application.Units;

namespace CondoScope.Web.Infrastructure;

public static class UnitLabelExtensions
{
    /// <summary>The unit number and owner, so a unit list shows whose unit is being picked.</summary>
    public static string PickerLabel(this UnitDto unit) =>
        string.IsNullOrWhiteSpace(unit.CurrentOwnerName) ? unit.UnitNumber : $"{unit.UnitNumber} ({unit.CurrentOwnerName})";
}

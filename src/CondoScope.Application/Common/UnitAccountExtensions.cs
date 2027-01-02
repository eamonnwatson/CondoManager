using CondoScope.Domain.Entities;

namespace CondoScope.Application.Common;

internal static class UnitAccountExtensions
{
    public static string OwnerLabel(this UnitAccount account) =>
        account.Owner is not { } owner ? "N/A"
        : account.IsCurrent ? owner.Name
        : $"{owner.Name} (former)";
}

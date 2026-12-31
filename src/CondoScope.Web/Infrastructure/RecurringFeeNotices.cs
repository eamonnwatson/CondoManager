using CondoScope.Application.FeeCharges;
using CondoScope.Application.RecurringFees;

namespace CondoScope.Web.Infrastructure;

internal static class RecurringFeeNotices
{
    /// <summary>Names the charges posted early that ending on this day takes back, or null when there are none.</summary>
    public static string? RemovalNotice(this RecurringFeeDto fee, DateOnly lastDay, IEnumerable<FeeChargeDto> charges)
    {
        var names = fee.UpcomingChargesAfter(lastDay, DateOnly.FromDateTime(DateTime.Today), charges)
            .Select(c => $"{c.Description} ({c.DueDate:yyyy-MM-dd})")
            .ToList();

        return names.Count == 0 ? null : $"Not due yet, so it will be removed: {string.Join(", ", names)}.";
    }
}

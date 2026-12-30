using CondoScope.Application.Common;
using CondoScope.Application.Ledger;

namespace CondoScope.Application.Statement;

internal static class StatementYear
{
    /// <summary>
    /// Narrows a full-history statement to one year, rolling everything earlier into a previous balance line.
    /// Expects activities in date order with running balances.
    /// </summary>
    public static StatementDto Apply(StatementDto history, int year, DateOnly today)
    {
        var start = ReportingYear.Start(year);
        var asOf = ReportingYear.AsOf(year, today);

        var upToDate = history.AccountActivities.Where(a => a.ActivityDate <= asOf).ToList();
        var previousBalance = upToDate.LastOrDefault(a => a.ActivityDate < start)?.Balance ?? 0m;
        var activities = upToDate.Where(a => a.ActivityDate >= start).ToList();
        var closingBalance = activities.Count > 0 ? activities[^1].Balance : previousBalance;

        if (previousBalance != 0)
            activities.Insert(0, new AccountActivityDto(start, "Previous balance", null, null, previousBalance));

        return history with
        {
            CurrentBalance = closingBalance,
            AccountStatus = closingBalance < 0 ? AccountStatus.Credit
                : closingBalance > 0 ? AccountStatus.Outstanding
                : AccountStatus.PaidInFull,
            AccountActivities = activities,
            PreviousBalance = previousBalance,
            LastPayment = upToDate.LastOrDefault(a => a.Payment.HasValue)
        };
    }
}

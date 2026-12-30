namespace CondoScope.Application.Common;

internal static class ReportingYear
{
    public static DateOnly Start(int year) => new(year, 1, 1);

    /// <summary>The last date to report on: today for the current year, Dec 31 for a past year.</summary>
    public static DateOnly AsOf(int year, DateOnly today)
    {
        var end = new DateOnly(year, 12, 31);
        return end < today ? end : today;
    }
}

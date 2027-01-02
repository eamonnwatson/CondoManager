using CondoScope.Application.Common;
using CondoScope.Application.Common.Mapping;
using CondoScope.Domain.Entities;

namespace CondoScope.Application.MonthlyStatus;

internal class MonthlyStatusMapper : IMapModule
{
    private const int GracePeriodDays = 5;

    public void RegisterMaps(IMapper mapper)
    {
        mapper.Register<UnitAccount, OwnerMonthlyStatusDto>(MapAccountToMonthlyStatus);
    }

    private static OwnerMonthlyStatusDto MapAccountToMonthlyStatus(UnitAccount account)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        return ForYear(account, today.Year, today);
    }

    /// <summary>One row per account. Someone other than the holder only gets a row if they were charged that year.</summary>
    internal static List<OwnerMonthlyStatusDto> ForYear(IEnumerable<UnitAccount> accounts, int year, DateOnly today)
    {
        var asOf = ReportingYear.AsOf(year, today);
        return accounts
            .Where(a => a.Covers(asOf) || a.FeeCharges.Any(fc => fc.DueDate.Year == year))
            .Select(a => ForYear(a, year, today))
            .ToList();
    }

    internal static OwnerMonthlyStatusDto ForYear(UnitAccount account, int year, DateOnly today)
    {
        // Post-dated payments do not settle anything until their date arrives.
        var received = account.Payments.Where(p => p.PaymentDate <= today);
        var monthStatuses = ComputeMonthStatuses(account.FeeCharges, received, year, today);

        return new OwnerMonthlyStatusDto(
            UnitNumber: account.Unit.UnitNumber,
            OwnerName: account.OwnerLabel(),
            MonthStatuses: monthStatuses);
    }

    internal static MonthlyPaymentStatus?[] ComputeMonthStatuses(IEnumerable<FeeCharge> feeCharges, IEnumerable<Payment> unitPayments, int year, DateOnly today)
    {
        var charges = feeCharges.OrderBy(fc => fc.DueDate).ToList();
        var payments = unitPayments.OrderBy(p => p.PaymentDate).ToList();

        var settledDates = AllocatePaymentsToCharges(charges, payments);

        var monthStatuses = new MonthlyPaymentStatus?[12];
        for (var month = 1; month <= 12; month++)
        {
            var chargesForMonth = charges.Where(c => c.DueDate.Year == year && c.DueDate.Month == month);

            MonthlyPaymentStatus? worstStatus = null;
            foreach (var charge in chargesForMonth)
            {
                if (charge.DueDate > today)
                    continue;

                var chargeStatus = settledDates[charge] is { } settledDate
                    ? settledDate <= charge.DueDate.AddDays(GracePeriodDays)
                        ? MonthlyPaymentStatus.Paid
                        : MonthlyPaymentStatus.Late
                    : MonthlyPaymentStatus.NotPaid;

                worstStatus = Worse(worstStatus, chargeStatus);
            }

            monthStatuses[month - 1] = worstStatus;
        }

        return monthStatuses;
    }

    internal static Dictionary<FeeCharge, DateOnly?> AllocatePaymentsToCharges(List<FeeCharge> charges, List<Payment> payments)
    {
        var settledDates = new Dictionary<FeeCharge, DateOnly?>();

        var paymentIndex = 0;
        var paymentRemaining = payments.Count > 0 ? payments[0].Amount : 0m;

        foreach (var charge in charges)
        {
            var remainingToCover = charge.Amount;
            DateOnly? settledDate = null;

            while (remainingToCover > 0 && paymentIndex < payments.Count)
            {
                if (paymentRemaining <= 0)
                {
                    paymentIndex++;
                    if (paymentIndex >= payments.Count)
                        break;

                    paymentRemaining = payments[paymentIndex].Amount;
                    continue;
                }

                var applied = Math.Min(paymentRemaining, remainingToCover);
                paymentRemaining -= applied;
                remainingToCover -= applied;

                if (remainingToCover <= 0)
                    settledDate = payments[paymentIndex].PaymentDate;
            }

            settledDates[charge] = remainingToCover <= 0 ? settledDate : null;
        }

        return settledDates;
    }

    private static MonthlyPaymentStatus? Worse(MonthlyPaymentStatus? current, MonthlyPaymentStatus candidate)
    {
        if (current is null)
            return candidate;

        return (current.Value, candidate) switch
        {
            (MonthlyPaymentStatus.NotPaid, _) => MonthlyPaymentStatus.NotPaid,
            (_, MonthlyPaymentStatus.NotPaid) => MonthlyPaymentStatus.NotPaid,
            (MonthlyPaymentStatus.Late, _) => MonthlyPaymentStatus.Late,
            (_, MonthlyPaymentStatus.Late) => MonthlyPaymentStatus.Late,
            _ => MonthlyPaymentStatus.Paid
        };
    }
}

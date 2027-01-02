using CondoScope.Application.Common;
using CondoScope.Application.Common.Mapping;
using CondoScope.Domain.Entities;
using CondoScope.Domain.Enums;

namespace CondoScope.Application.Ledger;

internal class LedgerMapper : IMapModule
{
    public void RegisterMaps(IMapper mapper)
    {
        mapper.Register<UnitAccount, LedgerDTO>(MapAccountToLedger);

        mapper.Register<AccountStatus, string>(status => status switch
        {
            AccountStatus.Credit => "Credit",
            AccountStatus.PaidInFull => "Paid",
            AccountStatus.Outstanding => "Outstanding",
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, null)
        });

    }

    private static LedgerDTO MapAccountToLedger(UnitAccount account) =>
        Build(account, DateOnly.MinValue, DateOnly.FromDateTime(DateTime.Today)) with { IsOtherOwner = !account.IsCurrent };

    internal static LedgerDTO ForYear(UnitAccount account, int year, DateOnly today) =>
        Build(account, ReportingYear.Start(year), ReportingYear.AsOf(year, today));

    /// <summary>
    /// One row per account. Whoever had the unit at the end of the period always gets a row;
    /// other owners (a seller still owing, say) only when there is money in theirs.
    /// </summary>
    internal static List<LedgerDTO> ForYear(IEnumerable<UnitAccount> accounts, int year, DateOnly today)
    {
        var asOf = ReportingYear.AsOf(year, today);
        return accounts
            .Select(account => ForYear(account, year, today) with { IsOtherOwner = !account.Covers(asOf) })
            .Where(row => !row.IsOtherOwner || HasMoney(row))
            .ToList();
    }

    private static bool HasMoney(LedgerDTO row) =>
        row.PreviousBalance != 0 || row.CondoFees != 0 || row.ReserveFund != 0 || row.OtherCharges != 0 || row.Payments != 0;

    private static LedgerDTO Build(UnitAccount account, DateOnly periodStart, DateOnly asOf)
    {
        var previousBalance =
            account.FeeCharges.Where(fc => fc.DueDate < periodStart).Sum(fc => fc.Amount)
            - account.Payments.Where(p => p.PaymentDate < periodStart).Sum(p => p.Amount);

        var fees = account.FeeCharges.Where(fc => fc.DueDate >= periodStart && fc.DueDate <= asOf).ToList();
        var condoFees = fees.Where(fc => fc.Category == ChargeCategory.CondoFee).Sum(fc => fc.Amount);
        var reserveFund = fees.Where(fc => fc.Category == ChargeCategory.ReserveFee).Sum(fc => fc.Amount);
        var otherCharges = fees.Where(fc => fc.Category == ChargeCategory.OtherFee).Sum(fc => fc.Amount);
        var payments = account.Payments.Where(p => p.PaymentDate >= periodStart && p.PaymentDate <= asOf).Sum(p => p.Amount);
        var balance = previousBalance + condoFees + reserveFund + otherCharges - payments;
        var status = balance < 0 ? AccountStatus.Credit : balance > 0 ? AccountStatus.Outstanding : AccountStatus.PaidInFull;

        return new LedgerDTO(
            UnitNumber: account.Unit.UnitNumber,
            OwnerName: account.OwnerLabel(),
            AccountStatus: status,
            CondoFees: condoFees,
            ReserveFund: reserveFund,
            OtherCharges: otherCharges,
            Payments: payments,
            Balance: balance,
            PreviousBalance: previousBalance,
            IsActive: account.Unit.IsActive
        );
    }
}

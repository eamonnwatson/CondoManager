using CondoScope.Application.Common;
using CondoScope.Application.Common.Mapping;
using CondoScope.Domain.Entities;
using CondoScope.Domain.Enums;

namespace CondoScope.Application.Ledger;

internal class LedgerMapper : IMapModule
{
    public void RegisterMaps(IMapper mapper)
    {
        mapper.Register<Unit, LedgerDTO>(MapUnitDetailsToLedger);

        mapper.Register<AccountStatus, string>(status => status switch
        {
            AccountStatus.Credit => "Credit",
            AccountStatus.PaidInFull => "Paid",
            AccountStatus.Outstanding => "Outstanding",
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, null)
        });

    }

    private static LedgerDTO MapUnitDetailsToLedger(Unit unit)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        return Build(unit, DateOnly.MinValue, today);
    }

    internal static LedgerDTO ForYear(Unit unit, int year, DateOnly today) =>
        Build(unit, ReportingYear.Start(year), ReportingYear.AsOf(year, today));

    private static LedgerDTO Build(Unit unit, DateOnly periodStart, DateOnly asOf)
    {
        var previousBalance =
            unit.FeeCharges.Where(fc => fc.DueDate < periodStart).Sum(fc => fc.Amount)
            - unit.Payments.Where(p => p.PaymentDate < periodStart).Sum(p => p.Amount);

        var fees = unit.FeeCharges.Where(fc => fc.DueDate >= periodStart && fc.DueDate <= asOf).ToList();
        var condoFees = fees.Where(fc => fc.Category == Domain.Enums.ChargeCategory.CondoFee).Sum(fc => fc.Amount);
        var reserveFund = fees.Where(fc => fc.Category == Domain.Enums.ChargeCategory.ReserveFee).Sum(fc => fc.Amount);
        var otherCharges = fees.Where(fc => fc.Category == Domain.Enums.ChargeCategory.OtherFee).Sum(fc => fc.Amount);
        var payments = unit.Payments.Where(p => p.PaymentDate >= periodStart && p.PaymentDate <= asOf).Sum(p => p.Amount);
        var balance = previousBalance + condoFees + reserveFund + otherCharges - payments;
        var status = balance < 0 ? AccountStatus.Credit : balance > 0 ? AccountStatus.Outstanding : AccountStatus.PaidInFull;

        return new LedgerDTO(
            UnitNumber: unit.UnitNumber,
            OwnerName: unit.CurrentOwner?.Name ?? "N/A",
            AccountStatus: status,
            CondoFees: condoFees,
            ReserveFund: reserveFund,
            OtherCharges: otherCharges,
            Payments: payments,
            Balance: balance,
            PreviousBalance: previousBalance,
            IsActive: unit.IsActive
        );
    }
}

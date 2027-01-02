using System.Reflection;
using CondoScope.Application.Ledger;
using CondoScope.Application.MonthlyStatus;
using CondoScope.Application.Statement;
using CondoScope.Domain.Entities;
using CondoScope.Domain.Enums;

namespace CondoScope.Application.UnitTests.Years;

[TestClass]
public class YearReportingTests
{
    private static readonly DateOnly Today = new(2027, 3, 15);

    // Unit's collections are only populated by EF, so tests fill the backing fields directly.
    private static Unit UnitWith((DateOnly Date, decimal Amount)[] charges, (DateOnly Date, decimal Amount)[] payments)
    {
        var unit = Unit.Create("101", "1 Main St", true, "t").Value;
        List<T> Field<T>(string name) =>
            (List<T>)typeof(Unit).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(unit)!;

        Field<FeeCharge>("feeCharges").AddRange(charges.Select(c =>
            FeeCharge.Create(c.Amount, c.Date, "Fee", ChargeCategory.CondoFee, ChargeScope.SpecificUnit, unit, "t").Value));
        Field<Payment>("payments").AddRange(payments.Select(p =>
            Payment.Create(p.Date, unit, p.Amount, PaymentMethod.ETransfer, null, null, "t").Value));
        return unit;
    }

    [TestMethod]
    [DataRow(300, 100, 200)]   // debt carries forward
    [DataRow(100, 250, -150)]  // credit carries forward
    public void Ledger_CarriesPriorYearBalanceIntoNewYear(int charged, int paid, int carried)
    {
        var unit = UnitWith(
            [(new DateOnly(2026, 12, 31), charged), (new DateOnly(2027, 1, 1), 100m)],
            [(new DateOnly(2026, 12, 31), paid)]);

        var result = LedgerMapper.ForYear(unit.Accounts().Single(), 2027, Today);

        Assert.AreEqual(carried, result.PreviousBalance);
        Assert.AreEqual(100m, result.CondoFees);
        Assert.AreEqual(0m, result.Payments);
        Assert.AreEqual(carried + 100m, result.Balance);
    }

    [TestMethod]
    public void Ledger_PastYearStopsAtDecember31()
    {
        var unit = UnitWith([(new DateOnly(2026, 6, 1), 100m)], [(new DateOnly(2027, 1, 1), 100m)]);

        Assert.AreEqual(100m, LedgerMapper.ForYear(unit.Accounts().Single(), 2026, Today).Balance);
    }

    [TestMethod]
    public void Ledger_IgnoresFutureDatedPayments()
    {
        var unit = UnitWith([(new DateOnly(2027, 1, 1), 100m)], [(Today.AddDays(1), 100m)]);

        var result = LedgerMapper.ForYear(unit.Accounts().Single(), 2027, Today);

        Assert.AreEqual(0m, result.Payments);
        Assert.AreEqual(100m, result.Balance);
    }

    [TestMethod]
    public void MonthlyStatus_IgnoresFutureDatedPayments_AndCountsLaterPaymentAsLate()
    {
        var future = UnitWith([(new DateOnly(2027, 3, 1), 100m)], [(Today.AddDays(1), 100m)]);
        var late = UnitWith([(new DateOnly(2026, 12, 1), 100m)], [(new DateOnly(2027, 1, 20), 100m)]);

        Assert.AreEqual(MonthlyPaymentStatus.NotPaid, MonthlyStatusMapper.ForYear(future.Accounts().Single(), 2027, Today).MonthStatuses[2]);
        Assert.AreEqual(MonthlyPaymentStatus.Late, MonthlyStatusMapper.ForYear(late.Accounts().Single(), 2026, Today).MonthStatuses[11]);
    }

    private static StatementDto History(params AccountActivityDto[] activities) =>
        new("101", "Owner", "1 Main St", "", "", 0m, AccountStatus.PaidInFull, activities);

    [TestMethod]
    public void Statement_AddsPreviousBalanceLine_AndKeepsLastPaymentFromEarlierYear()
    {
        var history = History(
            new(new DateOnly(2026, 11, 1), "Fee", 300m, null, 300m),
            new(new DateOnly(2026, 12, 1), "Payment Received", null, 100m, 200m),
            new(new DateOnly(2027, 1, 1), "Fee", 100m, null, 300m));

        var result = StatementYear.Apply(history, 2027, Today);
        var rows = result.AccountActivities.ToList();

        Assert.AreEqual(200m, result.PreviousBalance);
        Assert.AreEqual(300m, result.CurrentBalance);
        Assert.AreEqual(2, rows.Count);
        Assert.AreEqual("Previous balance", rows[0].Description);
        Assert.AreEqual(100m, result.LastPayment!.Payment);
    }

    [TestMethod]
    public void Statement_FirstYearHasNoPreviousBalanceLine()
    {
        var result = StatementYear.Apply(History(new AccountActivityDto(new DateOnly(2026, 1, 1), "Fee", 50m, null, 50m)), 2026, Today);

        Assert.AreEqual(0m, result.PreviousBalance);
        Assert.AreEqual(1, result.AccountActivities.Count());
        Assert.AreEqual(50m, result.CurrentBalance);
    }
}

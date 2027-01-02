using CondoScope.Application.MonthlyStatus;
using System.Reflection;
using CondoScope.Application.Ledger;
using CondoScope.Domain.Entities;
using CondoScope.Domain.Enums;

namespace CondoScope.Application.UnitTests.Ownership;

[TestClass]
public class OwnerAccountReportingTests
{
    private static readonly DateOnly Today = new(2027, 6, 30);
    private static readonly DateOnly Closing = new(2027, 3, 15);

    /// <summary>Seller was charged March 1 and never paid. Buyer was charged April 1 and paid it.</summary>
    private static Unit SoldUnit()
    {
        var unit = Unit.Create("101", "1 Main St", true, "t").Value;
        unit.AssignOwner(Owner.Create("Seller", null, null, "t").Value, new DateOnly(2025, 1, 1), "t");
        unit.AssignOwner(Owner.Create("Buyer", null, null, "t").Value, Closing, "t");

        List<T> Field<T>(string name) =>
            (List<T>)typeof(Unit).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(unit)!;

        Field<FeeCharge>("feeCharges").AddRange(new[] { new DateOnly(2027, 3, 1), new DateOnly(2027, 4, 1) }.Select(due =>
            FeeCharge.Create(100m, due, "Fee", ChargeCategory.CondoFee, ChargeScope.SpecificUnit, unit, "t").Value));
        Field<Payment>("payments").Add(
            Payment.Create(new DateOnly(2027, 4, 1), unit, 100m, PaymentMethod.ETransfer, null, null, "t").Value);
        return unit;
    }

    [TestMethod]
    public void Ledger_KeepsTheSellersDebtOffTheBuyer()
    {
        var rows = LedgerMapper.ForYear(SoldUnit().Accounts(), 2027, Today);

        Assert.HasCount(2, rows);
        Assert.AreEqual("Seller (former)", rows[0].OwnerName);
        Assert.AreEqual(100m, rows[0].Balance);
        Assert.IsTrue(rows[0].IsOtherOwner);
        Assert.AreEqual("Buyer", rows[1].OwnerName);
        Assert.AreEqual(0m, rows[1].Balance);
        Assert.IsFalse(rows[1].IsOtherOwner);
    }

    [TestMethod]
    public void Ledger_ForAYearBeforeTheSale_ShowsOnlyTheSeller()
    {
        var row = LedgerMapper.ForYear(SoldUnit().Accounts(), 2026, Today).Single();

        Assert.AreEqual("Seller (former)", row.OwnerName);
        Assert.IsFalse(row.IsOtherOwner);
    }

    [TestMethod]
    public void MonthlyStatus_ShowsEachOwnerTheirOwnMonths()
    {
        var rows = MonthlyStatusMapper.ForYear(SoldUnit().Accounts(), 2027, Today);

        Assert.HasCount(2, rows);
        Assert.AreEqual("Seller (former)", rows[0].OwnerName);
        Assert.AreEqual(MonthlyPaymentStatus.NotPaid, rows[0].MonthStatuses[2]);
        Assert.IsNull(rows[0].MonthStatuses[3]);
        Assert.IsNull(rows[1].MonthStatuses[2]);
        Assert.AreEqual(MonthlyPaymentStatus.Paid, rows[1].MonthStatuses[3]);
    }
}

using CondoScope.Application.MonthlyStatus;
using CondoScope.Domain.Entities;
using CondoScope.Domain.Enums;

namespace CondoScope.Application.UnitTests.MonthlyStatus;

[TestClass]
public class MonthlyStatusMapperTests
{
    private static readonly int Year = DateTime.Today.Year;

    private static Unit CreateUnit(string unitNumber = "101") =>
        Unit.Create(unitNumber, "123 Main St", true, "creator").Value;

    private static FeeCharge CreateCharge(Unit unit, DateOnly dueDate, decimal amount = 100m, string description = "Condo Fee") =>
        FeeCharge.Create(amount, dueDate, description, ChargeCategory.CondoFee, ChargeScope.SpecificUnit, unit, "creator").Value;

    private static Payment CreatePayment(Unit unit, DateOnly paymentDate, decimal amount) =>
        Payment.Create(paymentDate, unit, amount, PaymentMethod.ETransfer, null, null, "creator").Value;

    [TestMethod]
    public void ComputeMonthStatuses_PaymentWithinFiveDaysOfDueDate_ReturnsPaid()
    {
        var unit = CreateUnit();
        var dueDate = new DateOnly(Year, 3, 1);
        var charge = CreateCharge(unit, dueDate);
        var payment = CreatePayment(unit, dueDate.AddDays(5), 100m);

        var statuses = MonthlyStatusMapper.ComputeMonthStatuses([charge], [payment], Year, new DateOnly(Year, 12, 31));

        Assert.AreEqual(MonthlyPaymentStatus.Paid, statuses[2]);
    }

    [TestMethod]
    public void ComputeMonthStatuses_PaymentMoreThanFiveDaysAfterDueDate_ReturnsLate()
    {
        var unit = CreateUnit();
        var dueDate = new DateOnly(Year, 3, 1);
        var charge = CreateCharge(unit, dueDate);
        var payment = CreatePayment(unit, dueDate.AddDays(6), 100m);

        var statuses = MonthlyStatusMapper.ComputeMonthStatuses([charge], [payment], Year, new DateOnly(Year, 12, 31));

        Assert.AreEqual(MonthlyPaymentStatus.Late, statuses[2]);
    }

    [TestMethod]
    public void ComputeMonthStatuses_NoPaymentAndDueDatePassed_ReturnsNotPaid()
    {
        var unit = CreateUnit();
        var dueDate = new DateOnly(Year, 3, 1);
        var charge = CreateCharge(unit, dueDate);

        var statuses = MonthlyStatusMapper.ComputeMonthStatuses([charge], [], Year, new DateOnly(Year, 6, 1));

        Assert.AreEqual(MonthlyPaymentStatus.NotPaid, statuses[2]);
    }

    [TestMethod]
    public void ComputeMonthStatuses_PartialPayment_ReturnsNotPaid()
    {
        var unit = CreateUnit();
        var dueDate = new DateOnly(Year, 3, 1);
        var charge = CreateCharge(unit, dueDate, amount: 100m);
        var payment = CreatePayment(unit, dueDate.AddDays(1), 60m);

        var statuses = MonthlyStatusMapper.ComputeMonthStatuses([charge], [payment], Year, new DateOnly(Year, 6, 1));

        Assert.AreEqual(MonthlyPaymentStatus.NotPaid, statuses[2]);
    }

    [TestMethod]
    public void ComputeMonthStatuses_FutureDueDate_ReturnsNull()
    {
        var unit = CreateUnit();
        var dueDate = new DateOnly(Year, 12, 1);
        var charge = CreateCharge(unit, dueDate);

        var statuses = MonthlyStatusMapper.ComputeMonthStatuses([charge], [], Year, new DateOnly(Year, 3, 1));

        Assert.IsNull(statuses[11]);
    }

    [TestMethod]
    public void ComputeMonthStatuses_NoChargeForMonth_ReturnsNull()
    {
        var statuses = MonthlyStatusMapper.ComputeMonthStatuses([], [], Year, new DateOnly(Year, 6, 1));

        Assert.IsNull(statuses[0]);
    }

    [TestMethod]
    public void ComputeMonthStatuses_SinglePaymentCoveringTwoMonths_MarksBothMonthsPaid()
    {
        var unit = CreateUnit();
        var januaryCharge = CreateCharge(unit, new DateOnly(Year, 1, 1), amount: 100m, description: "January Fee");
        var februaryCharge = CreateCharge(unit, new DateOnly(Year, 2, 1), amount: 100m, description: "February Fee");
        var payment = CreatePayment(unit, new DateOnly(Year, 2, 3), 200m);

        var statuses = MonthlyStatusMapper.ComputeMonthStatuses(
            [januaryCharge, februaryCharge], [payment], Year, new DateOnly(Year, 6, 1));

        Assert.AreEqual(MonthlyPaymentStatus.Late, statuses[0]);
        Assert.AreEqual(MonthlyPaymentStatus.Paid, statuses[1]);
    }

    [TestMethod]
    public void ComputeMonthStatuses_OverpaymentInJune_CarriesForwardToFutureMonths()
    {
        var unit = CreateUnit();
        var juneCharge = CreateCharge(unit, new DateOnly(Year, 6, 1), amount: 100m, description: "June Fee");
        var julyCharge = CreateCharge(unit, new DateOnly(Year, 7, 1), amount: 100m, description: "July Fee");
        var augustCharge = CreateCharge(unit, new DateOnly(Year, 8, 1), amount: 100m, description: "August Fee");
        var payment = CreatePayment(unit, new DateOnly(Year, 6, 15), 300m);

        var statuses = MonthlyStatusMapper.ComputeMonthStatuses(
            [juneCharge, julyCharge, augustCharge], [payment], Year, new DateOnly(Year, 12, 31));

        Assert.AreEqual(MonthlyPaymentStatus.Late, statuses[5]);
        Assert.AreEqual(MonthlyPaymentStatus.Paid, statuses[6]);
        Assert.AreEqual(MonthlyPaymentStatus.Paid, statuses[7]);
    }

    [TestMethod]
    public void ComputeMonthStatuses_MultipleChargesInSameMonthOneUnpaid_ReturnsWorstStatusNotPaid()
    {
        var unit = CreateUnit();
        var dueDate = new DateOnly(Year, 3, 1);
        var condoFee = CreateCharge(unit, dueDate, amount: 100m, description: "Condo Fee");
        var reserveFee = FeeCharge.Create(50m, dueDate, "Reserve Fee", ChargeCategory.ReserveFee, ChargeScope.SpecificUnit, unit, "creator").Value;
        var payment = CreatePayment(unit, dueDate, 100m);

        var statuses = MonthlyStatusMapper.ComputeMonthStatuses(
            [condoFee, reserveFee], [payment], Year, new DateOnly(Year, 6, 1));

        Assert.AreEqual(MonthlyPaymentStatus.NotPaid, statuses[2]);
    }

    [TestMethod]
    public void ComputeMonthStatuses_MultipleChargesInSameMonthAllPaidOnTime_ReturnsPaid()
    {
        var unit = CreateUnit();
        var dueDate = new DateOnly(Year, 3, 1);
        var condoFee = CreateCharge(unit, dueDate, amount: 100m, description: "Condo Fee");
        var reserveFee = FeeCharge.Create(50m, dueDate, "Reserve Fee", ChargeCategory.ReserveFee, ChargeScope.SpecificUnit, unit, "creator").Value;
        var payment = CreatePayment(unit, dueDate.AddDays(1), 150m);

        var statuses = MonthlyStatusMapper.ComputeMonthStatuses(
            [condoFee, reserveFee], [payment], Year, new DateOnly(Year, 6, 1));

        Assert.AreEqual(MonthlyPaymentStatus.Paid, statuses[2]);
    }
}

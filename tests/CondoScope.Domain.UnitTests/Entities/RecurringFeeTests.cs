using CondoScope.Domain.Entities;
using CondoScope.Domain.Enums;
using FluentResults;

namespace CondoScope.Domain.UnitTests.Entities;

[TestClass]
public class RecurringFeeTests
{
    private static readonly DateOnly Jan1 = new(2027, 1, 1);

    private static Unit CreateUnit(string number, bool isActive = true) =>
        Unit.Create(number, "Main St", isActive, "test").Value;

    private static RecurringFee CreateFee(DateOnly? startDate = null, DateOnly? endDate = null, Ulid? unitId = null,
        RecurrenceFrequency frequency = RecurrenceFrequency.Monthly) =>
        RecurringFee.Create("Condo Fees", 250m, ChargeCategory.CondoFee, frequency, startDate ?? Jan1, endDate, unitId, "test").Value;

    [TestMethod]
    public void Create_WithValidValues_SetsFieldsAndNextChargeDate()
    {
        var fee = CreateFee();

        Assert.AreEqual(250m, fee.Amount);
        Assert.AreEqual(ChargeScope.AllUnits, fee.Scope);
        Assert.AreEqual(Jan1, fee.NextChargeDate);
        Assert.IsFalse(fee.HasPosted);
        Assert.IsFalse(fee.IsEnded);
    }

    [TestMethod]
    [DataRow(" ", 250, null)]
    [DataRow("Condo Fees", 0, null)]
    [DataRow("Condo Fees", -5, null)]
    [DataRow("Condo Fees", 250, "2026-12-31")]
    public void Create_WithInvalidValues_ReturnsFailure(string description, int amount, string? endDate)
    {
        DateOnly? end = endDate is null ? null : DateOnly.ParseExact(endDate, "yyyy-MM-dd");

        var result = RecurringFee.Create(description, amount, ChargeCategory.CondoFee, RecurrenceFrequency.Monthly, Jan1, end, null, "test");

        Assert.IsTrue(result.IsFailed);
    }

    [TestMethod]
    public void PostDue_WhenSeveralMonthsAreDue_PostsOneChargePerMonth()
    {
        var fee = CreateFee();

        var charges = fee.PostDue(new DateOnly(2027, 3, 15), [CreateUnit("101")], "test");

        CollectionAssert.AreEqual(new[] { "January Condo Fees", "February Condo Fees", "March Condo Fees" },
            charges.Select(c => c.Description).ToArray());
        CollectionAssert.AreEqual(new[] { Jan1, Jan1.AddMonths(1), Jan1.AddMonths(2) }, charges.Select(c => c.DueDate).ToArray());
        Assert.IsTrue(charges.All(c => c.RecurringFeeId == fee.Id && c.OccurrenceDate == c.DueDate && c.Amount == 250m));
        Assert.AreEqual(new DateOnly(2027, 4, 1), fee.NextChargeDate);
    }

    [TestMethod]
    public void PostDue_CalledAgain_PostsNothing()
    {
        var fee = CreateFee();
        var unit = CreateUnit("101");
        fee.PostDue(Jan1, [unit], "test");

        Assert.IsEmpty(fee.PostDue(Jan1, [unit], "test"));
    }

    [TestMethod]
    public void PostDue_BeforeFirstCharge_PostsNothing()
    {
        Assert.IsEmpty(CreateFee().PostDue(Jan1.AddDays(-1), [CreateUnit("101")], "test"));
    }

    [TestMethod]
    public void PostDue_StartingOnThe31st_UsesLastDayOfShorterMonths()
    {
        var fee = CreateFee(new DateOnly(2027, 1, 31));

        var charges = fee.PostDue(new DateOnly(2027, 3, 31), [CreateUnit("101")], "test");

        CollectionAssert.AreEqual(new[] { new DateOnly(2027, 1, 31), new DateOnly(2027, 2, 28), new DateOnly(2027, 3, 31) },
            charges.Select(c => c.DueDate).ToArray());
    }

    [TestMethod]
    [DataRow(RecurrenceFrequency.Quarterly, 3)]
    [DataRow(RecurrenceFrequency.Yearly, 12)]
    public void PostDue_MovesNextChargeByFrequency(RecurrenceFrequency frequency, int months)
    {
        var fee = CreateFee(frequency: frequency);

        fee.PostDue(Jan1, [CreateUnit("101")], "test");

        Assert.AreEqual(Jan1.AddMonths(months), fee.NextChargeDate);
    }

    [TestMethod]
    public void PostDue_AllUnits_SkipsInactiveUnits()
    {
        var active = CreateUnit("101");

        var charge = CreateFee().PostDue(Jan1, [active, CreateUnit("102", isActive: false)], "test").Single();

        Assert.AreEqual(active, charge.Units.Single());
    }

    [TestMethod]
    public void PostDue_OneUnit_ChargesOnlyThatUnit()
    {
        var target = CreateUnit("102");

        var charge = CreateFee(unitId: target.Id).PostDue(Jan1, [CreateUnit("101"), target], "test").Single();

        Assert.AreEqual(target, charge.Units.Single());
        Assert.AreEqual(ChargeScope.SpecificUnit, charge.Scope);
    }

    [TestMethod]
    public void PostDue_WithNoUnitToCharge_PostsNothingAndStaysDue()
    {
        var fee = CreateFee();

        Assert.IsEmpty(fee.PostDue(Jan1, [], "test"));
        Assert.AreEqual(Jan1, fee.NextChargeDate);
    }

    [TestMethod]
    public void PostDue_WithEndDate_PostsUpToAndIncludingItThenEnds()
    {
        var fee = CreateFee(endDate: Jan1.AddMonths(1));

        var charges = fee.PostDue(new DateOnly(2027, 6, 1), [CreateUnit("101")], "test");

        Assert.HasCount(2, charges);
        Assert.IsTrue(fee.IsEnded);
    }
}

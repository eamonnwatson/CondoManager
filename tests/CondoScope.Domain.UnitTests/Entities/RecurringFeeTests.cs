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
}

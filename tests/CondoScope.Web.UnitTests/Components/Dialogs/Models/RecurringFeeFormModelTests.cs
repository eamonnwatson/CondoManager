using System.ComponentModel.DataAnnotations;
using CondoScope.Application.FeeCharges;
using CondoScope.Application.Units;
using CondoScope.Domain.Entities;
using CondoScope.Domain.Enums;
using CondoScope.Web.Components.Dialogs.Models;

namespace CondoScope.Web.UnitTests.Components.Dialogs.Models;

[TestClass]
public class RecurringFeeFormModelTests
{
    private static RecurringFeeFormModel CreateModel(string appliesTo = RecurringFeeFormModel.AllUnits) => new()
    {
        Description = "Condo Fees",
        Amount = 250m,
        StartDate = new DateTime(2027, 1, 15),
        AppliesTo = appliesTo
    };

    private static FeeChargeDto Charge(DateOnly dueDate, ChargeCategory category = ChargeCategory.CondoFee, string? unitId = null) =>
        new("id", dueDate, "Charge", 250m, category, unitId is null ? ChargeScope.AllUnits : ChargeScope.SpecificUnit,
            unitId is null ? [] : [new UnitDto(unitId, unitId, "", "", "")]);

    private static bool IsValid(RecurringFeeFormModel model) =>
        Validator.TryValidateObject(model, new ValidationContext(model), null, validateAllProperties: true);

    [TestMethod]
    public void Validate_ValidModel_Passes() => Assert.IsTrue(IsValid(CreateModel()));

    [TestMethod]
    public void Validate_ZeroAmount_Fails()
    {
        var model = CreateModel();
        model.Amount = 0m;
        Assert.IsFalse(IsValid(model));
    }

    [TestMethod]
    public void Validate_EndBeforeStart_Fails()
    {
        var model = CreateModel();
        model.EndDate = new DateTime(2027, 1, 14);
        Assert.IsFalse(IsValid(model));
    }

    [TestMethod]
    public void UnitId_ForAllUnits_IsNull() => Assert.IsNull(CreateModel().UnitId);

    [TestMethod]
    public void FindDuplicates_SameCategoryFromStartMonthOn_IsReported()
    {
        FeeChargeDto[] charges =
        [
            Charge(new DateOnly(2027, 1, 1)),
            Charge(new DateOnly(2026, 12, 31)),
            Charge(new DateOnly(2027, 1, 1), ChargeCategory.ReserveFee)
        ];

        Assert.AreEqual(charges[0], CreateModel().FindDuplicates(charges).Single());
    }

    [TestMethod]
    public void FindDuplicates_ForOneUnit_IgnoresOtherUnits()
    {
        FeeChargeDto[] charges = [Charge(new DateOnly(2027, 1, 1), unitId: "101"), Charge(new DateOnly(2027, 1, 1), unitId: "102")];

        Assert.AreEqual(charges[1], CreateModel("102").FindDuplicates(charges).Single());
    }

    [TestMethod]
    public void StartDate_ByDefault_IsAFirstOfTheMonthThatDoesNotPostStraightAway()
    {
        var start = new RecurringFeeFormModel().StartDate!.Value;

        Assert.AreEqual(1, start.Day);
        Assert.IsTrue(start > DateTime.Today.AddDays(RecurringFee.DaysPostedEarly));
    }
}

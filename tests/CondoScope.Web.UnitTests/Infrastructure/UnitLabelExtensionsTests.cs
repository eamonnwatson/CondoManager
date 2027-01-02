using CondoScope.Application.Units.Queries.GetUnitAccounts;
using CondoScope.Application.Units;
using CondoScope.Web.Infrastructure;

namespace CondoScope.Web.UnitTests.Infrastructure;

[TestClass]
public class UnitLabelExtensionsTests
{
    private static readonly UnitDto unit = new("1", "101", "12 Main St", "2", "Jane Doe");

    [TestMethod]
    public void PickerLabel_ShowsTheOwnerAfterTheUnitNumber() =>
        Assert.AreEqual("101 (Jane Doe)", unit.PickerLabel());

    [TestMethod]
    public void PickerLabel_WithoutOwner_ShowsOnlyTheUnitNumber() =>
        Assert.AreEqual("101", (unit with { CurrentOwnerName = "" }).PickerLabel());

    [TestMethod]
    public void AccountLabel_ForAFormerOwner_ShowsWhenTheyLeftAndWhatTheyOwe() =>
        Assert.AreEqual($"Sam Seller (until 2027-03-15, owes {500m:C2})",
            new UnitAccountDto("1", "2", "Sam Seller", new DateOnly(2027, 3, 15), 500m).AccountLabel());

    [TestMethod]
    public void AccountLabel_ForTheCurrentOwner_SaysSo() =>
        Assert.AreEqual("Jane Doe (current)", new UnitAccountDto("1", "3", "Jane Doe", null, 0m).AccountLabel());
}

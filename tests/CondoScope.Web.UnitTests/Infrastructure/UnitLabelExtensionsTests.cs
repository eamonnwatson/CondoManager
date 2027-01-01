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
}

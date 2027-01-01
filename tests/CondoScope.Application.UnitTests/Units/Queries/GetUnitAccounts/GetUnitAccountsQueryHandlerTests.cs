using System.Reflection;
using CondoScope.Domain.Enums;
using CondoScope.Application.Common.Interfaces;
using CondoScope.Application.Units.Queries.GetUnitAccounts;
using CondoScope.Domain.Entities;
using FluentResults;
using Moq;

namespace CondoScope.Application.UnitTests.Units.Queries.GetUnitAccounts;

[TestClass]
public class GetUnitAccountsQueryHandlerTests
{
    [TestMethod]
    public async Task Handle_ListsEveryOwnerOfAUnitAndWhenTheyLeft()
    {
        var unit = Unit.Create("101", "A", true, "t").Value;
        unit.AssignOwner(Owner.Create("Seller", null, null, "t").Value, new DateOnly(2025, 1, 1), "t");
        unit.AssignOwner(Owner.Create("Buyer", null, null, "t").Value, new DateOnly(2026, 6, 1), "t");
        var repository = new Mock<IUnitsRepository>();
        repository.Setup(r => r.GetAllWithDetailsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok<IReadOnlyList<Unit>>([unit]));

        var result = await new GetUnitAccountsQueryHandler(repository.Object).Handle(new GetUnitAccountsQuery(), CancellationToken.None);

        var accounts = result.Value;
        Assert.HasCount(2, accounts);
        Assert.AreEqual("Seller", accounts[0].OwnerName);
        Assert.AreEqual(new DateOnly(2026, 6, 1), accounts[0].To);
        Assert.IsNull(accounts[1].To);
        Assert.AreEqual(unit.Id.ToString(), accounts[1].UnitId);
        Assert.AreEqual(0m, accounts[1].Balance);
    }

    [TestMethod]
    public async Task BalanceBefore_LeavesOutWhatWouldMoveToTheBuyer()
    {
        var unit = Unit.Create("101", "A", true, "t").Value;
        unit.AssignOwner(Owner.Create("Seller", null, null, "t").Value, new DateOnly(2025, 1, 1), "t");
        var charges = (List<FeeCharge>)typeof(Unit).GetField("feeCharges", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(unit)!;
        charges.AddRange(new[] { new DateOnly(2026, 10, 1), new DateOnly(2026, 11, 1) }.Select(due =>
            FeeCharge.Create(100m, due, "Fee", ChargeCategory.CondoFee, ChargeScope.SpecificUnit, unit, "t").Value));
        var repository = new Mock<IUnitsRepository>();
        repository.Setup(r => r.GetAllWithDetailsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok<IReadOnlyList<Unit>>([unit]));

        var result = await new GetUnitAccountsQueryHandler(repository.Object).Handle(new GetUnitAccountsQuery(), CancellationToken.None);

        Assert.AreEqual(100m, result.Value[0].BalanceBefore(new DateOnly(2026, 10, 15)));
    }
}

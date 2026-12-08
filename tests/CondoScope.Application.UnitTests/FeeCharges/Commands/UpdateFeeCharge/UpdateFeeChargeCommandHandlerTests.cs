using CondoScope.Application.Common.Interfaces;
using CondoScope.Application.Common.Mapping;
using CondoScope.Application.FeeCharges;
using CondoScope.Application.FeeCharges.Commands;
using CondoScope.Application.Units;
using CondoScope.Domain.Entities;
using CondoScope.Domain.Enums;
using FluentResults;
using Moq;

namespace CondoScope.Application.UnitTests.FeeCharges.Commands.UpdateFeeCharge;

[TestClass]
public class UpdateFeeChargeCommandHandlerTests
{
    private readonly Mock<IFeeChargeRepository> feeChargeRepositoryMock = new(MockBehavior.Strict);
    private readonly Mock<IUnitsRepository> unitsRepositoryMock = new(MockBehavior.Strict);
    private readonly Mock<IMapper> mapperMock = new(MockBehavior.Strict);

    [TestMethod]
    public async Task Handle_WhenFeeChargeFound_ReturnsUpdatedDto()
    {
        var unit = Unit.Create("101", "Address", true, "System").Value;
        var feeCharge = FeeCharge.Create(100m, new DateOnly(2025, 1, 1), "Old", ChargeCategory.CondoFee, ChargeScope.AllUnits, null, "System", [unit]).Value;
        var command = new UpdateFeeChargeCommand(feeCharge.Id.ToString(), new DateOnly(2025, 2, 1), "New", 125m, ChargeCategory.ReserveFee, ChargeScope.SpecificUnit, unit.Id.ToString());
        var expected = new FeeChargeDto(feeCharge.Id.ToString(), command.DueDate, command.Description, command.Amount, command.Category, command.Scope, []);

        feeChargeRepositoryMock.Setup(r => r.GetByIdAsync(feeCharge.Id, It.IsAny<CancellationToken>())).ReturnsAsync(Result.Ok(feeCharge));
        unitsRepositoryMock.Setup(r => r.GetAllWithCurrentOwnerAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Result.Ok<IReadOnlyList<Unit>>([unit]));
        feeChargeRepositoryMock.Setup(r => r.UpdateAsync(feeCharge, It.IsAny<CancellationToken>())).ReturnsAsync(Result.Ok(feeCharge));
        mapperMock.Setup(m => m.Map<FeeChargeDto>(It.IsAny<object>())).Returns(expected);

        var handler = new UpdateFeeChargeCommandHandler(feeChargeRepositoryMock.Object, unitsRepositoryMock.Object, mapperMock.Object);
        var result = await handler.Handle(command, CancellationToken.None);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual("New", feeCharge.Description);
        Assert.AreEqual(125m, feeCharge.Amount);
        Assert.AreEqual(expected, result.Value);
    }

    [TestMethod]
    public async Task Handle_WhenFeeChargeNotFound_ReturnsFailure()
    {
        var feeChargeId = Ulid.NewUlid();
        feeChargeRepositoryMock.Setup(r => r.GetByIdAsync(feeChargeId, It.IsAny<CancellationToken>())).ReturnsAsync(Result.Fail<FeeCharge>("Fee charge not found."));

        var handler = new UpdateFeeChargeCommandHandler(feeChargeRepositoryMock.Object, unitsRepositoryMock.Object, mapperMock.Object);
        var result = await handler.Handle(new UpdateFeeChargeCommand(feeChargeId.ToString(), DateOnly.FromDateTime(DateTime.Today), "Fee", 100m, ChargeCategory.CondoFee, ChargeScope.AllUnits, ""), CancellationToken.None);

        Assert.IsTrue(result.IsFailed);
        unitsRepositoryMock.Verify(r => r.GetAllWithCurrentOwnerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}

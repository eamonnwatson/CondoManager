using CondoScope.Application.Common.Interfaces;
using CondoScope.Application.FeeCharges.Commands;
using CondoScope.Domain.Entities;
using CondoScope.Domain.Enums;
using FluentResults;
using Moq;

namespace CondoScope.Application.UnitTests.FeeCharges.Commands.DeleteFeeCharge;

[TestClass]
public class DeleteFeeChargeCommandHandlerTests
{
    private readonly Mock<IFeeChargeRepository> feeChargeRepositoryMock = new(MockBehavior.Strict);

    [TestMethod]
    public async Task Handle_WhenFeeChargeFound_ReturnsSuccess()
    {
        var unit = Unit.Create("101", "Address", true, "System").Value;
        var feeCharge = FeeCharge.Create(100m, new DateOnly(2025, 1, 1), "Fee", ChargeCategory.CondoFee, ChargeScope.AllUnits, null, "System", [unit]).Value;
        feeChargeRepositoryMock.Setup(r => r.GetByIdAsync(feeCharge.Id, It.IsAny<CancellationToken>())).ReturnsAsync(Result.Ok(feeCharge));
        feeChargeRepositoryMock.Setup(r => r.DeleteAsync(feeCharge, It.IsAny<CancellationToken>())).ReturnsAsync(Result.Ok());

        var handler = new DeleteFeeChargeCommandHandler(feeChargeRepositoryMock.Object);
        var result = await handler.Handle(new DeleteFeeChargeCommand(feeCharge.Id.ToString()), CancellationToken.None);

        Assert.IsTrue(result.IsSuccess);
        feeChargeRepositoryMock.Verify(r => r.DeleteAsync(feeCharge, It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task Handle_WhenFeeChargeNotFound_ReturnsFailure()
    {
        var feeChargeId = Ulid.NewUlid();
        feeChargeRepositoryMock.Setup(r => r.GetByIdAsync(feeChargeId, It.IsAny<CancellationToken>())).ReturnsAsync(Result.Fail<FeeCharge>("Fee charge not found."));

        var handler = new DeleteFeeChargeCommandHandler(feeChargeRepositoryMock.Object);
        var result = await handler.Handle(new DeleteFeeChargeCommand(feeChargeId.ToString()), CancellationToken.None);

        Assert.IsTrue(result.IsFailed);
        feeChargeRepositoryMock.Verify(r => r.DeleteAsync(It.IsAny<FeeCharge>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}

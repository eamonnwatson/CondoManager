using CondoScope.Application.Common.Interfaces;
using CondoScope.Application.Owners.Commands;
using CondoScope.Domain.Entities;
using FluentResults;
using Moq;

namespace CondoScope.Application.UnitTests.Owners.Commands.DeleteOwner;

[TestClass]
public class DeleteOwnerCommandHandlerTests
{
    private readonly Mock<IOwnersRepository> ownersRepositoryMock = new(MockBehavior.Strict);

    [TestMethod]
    public async Task Handle_WhenOwnerFound_ReturnsSuccess()
    {
        var owner = Owner.Create("Owner", null, null, "System").Value;
        ownersRepositoryMock.Setup(r => r.GetByIdAsync(owner.Id, It.IsAny<CancellationToken>())).ReturnsAsync(Result.Ok(owner));
        ownersRepositoryMock.Setup(r => r.DeleteAsync(owner, It.IsAny<CancellationToken>())).ReturnsAsync(Result.Ok());

        var handler = new DeleteOwnerCommandHandler(ownersRepositoryMock.Object, unitsRepositoryMock.Object);
        var result = await handler.Handle(new DeleteOwnerCommand(owner.Id.ToString()), CancellationToken.None);

        Assert.IsTrue(result.IsSuccess);
        ownersRepositoryMock.Verify(r => r.DeleteAsync(owner, It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task Handle_WhenOwnerNotFound_ReturnsFailure()
    {
        var ownerId = Ulid.NewUlid();
        ownersRepositoryMock.Setup(r => r.GetByIdAsync(ownerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail<Owner>("Owner not found."));

        var handler = new DeleteOwnerCommandHandler(ownersRepositoryMock.Object, unitsRepositoryMock.Object);
        var result = await handler.Handle(new DeleteOwnerCommand(ownerId.ToString()), CancellationToken.None);

        Assert.IsTrue(result.IsFailed);
        ownersRepositoryMock.Verify(r => r.DeleteAsync(It.IsAny<Owner>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private readonly Mock<IUnitsRepository> unitsRepositoryMock = new(MockBehavior.Strict);

    [TestMethod]
    public async Task Handle_WhenTheOwnerHasSinceSold_FailsAndDeletesNothing()
    {
        var unit = Unit.Create("101", "A", true, "t").Value;
        var seller = Owner.Create("Seller", null, null, "t").Value;
        unit.AssignOwner(seller, new DateOnly(2025, 1, 1), "t");
        unit.AssignOwner(Owner.Create("Buyer", null, null, "t").Value, new DateOnly(2026, 6, 1), "t");
        ownersRepositoryMock.Setup(r => r.GetByIdAsync(seller.Id, It.IsAny<CancellationToken>())).ReturnsAsync(Result.Ok(seller));
        unitsRepositoryMock.Setup(r => r.GetByIdWithDetailsAsync(unit.Id, It.IsAny<CancellationToken>())).ReturnsAsync(Result.Ok(unit));
        var handler = new DeleteOwnerCommandHandler(ownersRepositoryMock.Object, unitsRepositoryMock.Object);

        var result = await handler.Handle(new DeleteOwnerCommand(seller.Id.ToString()), CancellationToken.None);

        Assert.IsTrue(result.IsFailed);
        ownersRepositoryMock.Verify(r => r.DeleteAsync(It.IsAny<Owner>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}

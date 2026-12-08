using CondoScope.Application.Common.Interfaces;
using CondoScope.Application.Units.Commands;
using CondoScope.Domain.Entities;
using FluentResults;
using Moq;

namespace CondoScope.Application.UnitTests.Units.Commands;

[TestClass]
public class UpdateUnitCommandHandlerTests
{
    private readonly Mock<IUnitsRepository> unitsRepositoryMock = new(MockBehavior.Strict);

    private UpdateUnitCommandHandler CreateHandler() => new(unitsRepositoryMock.Object);

    [TestMethod]
    public async Task Handle_WhenUpdateSucceeds_ReturnsMappedUnitDto()
    {
        // Arrange
        var unit = Unit.Create("101", "123 Main St", true, "System").Value;
        var command = new UpdateUnitCommand(unit.Id.ToString(), "102", "456 Oak St");

        unitsRepositoryMock
            .Setup(r => r.GetByIdWithDetailsAsync(unit.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok(unit));

        unitsRepositoryMock
            .Setup(r => r.UpdateAsync(unit, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Unit u, CancellationToken _) => Result.Ok(u));

        var handler = CreateHandler();

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(unit.Id.ToString(), result.Value.UnitId);
        Assert.AreEqual(command.UnitNumber, result.Value.UnitNumber);
        Assert.AreEqual(command.Address, result.Value.Address);
        Assert.AreEqual(command.UnitNumber, unit.UnitNumber);
        Assert.AreEqual(command.Address, unit.Address);

        unitsRepositoryMock.Verify(r => r.GetByIdWithDetailsAsync(unit.Id, It.IsAny<CancellationToken>()), Times.Once);
        unitsRepositoryMock.Verify(r => r.UpdateAsync(unit, It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task Handle_WhenUnitNotFound_ReturnsFailure()
    {
        // Arrange
        var unitId = Ulid.NewUlid();
        var command = new UpdateUnitCommand(unitId.ToString(), "102", "456 Oak St");
        var error = new Error("not found");

        unitsRepositoryMock
            .Setup(r => r.GetByIdWithDetailsAsync(unitId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail<Unit>(error));

        var handler = CreateHandler();

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.IsTrue(result.IsFailed);
        CollectionAssert.Contains(result.Errors.ToList(), error);

        unitsRepositoryMock.Verify(r => r.GetByIdWithDetailsAsync(unitId, It.IsAny<CancellationToken>()), Times.Once);
        unitsRepositoryMock.Verify(r => r.UpdateAsync(It.IsAny<Unit>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task Handle_WhenUpdateAsyncFails_ReturnsFailure()
    {
        // Arrange
        var unit = Unit.Create("101", "123 Main St", true, "System").Value;
        var command = new UpdateUnitCommand(unit.Id.ToString(), "102", "456 Oak St");
        var error = new Error("update failed");

        unitsRepositoryMock
            .Setup(r => r.GetByIdWithDetailsAsync(unit.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok(unit));

        unitsRepositoryMock
            .Setup(r => r.UpdateAsync(unit, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail<Unit>(error));

        var handler = CreateHandler();

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.IsTrue(result.IsFailed);
        CollectionAssert.Contains(result.Errors.ToList(), error);

        unitsRepositoryMock.Verify(r => r.UpdateAsync(unit, It.IsAny<CancellationToken>()), Times.Once);
    }
}

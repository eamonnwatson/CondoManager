using CondoScope.Application.Common.Interfaces;
using CondoScope.Application.Common.Mapping;
using CondoScope.Application.Owners;
using CondoScope.Application.Owners.Commands;
using CondoScope.Domain.Entities;
using FluentResults;
using Moq;

namespace CondoScope.Application.UnitTests.Owners.Commands.UpdateOwner;

[TestClass]
public class UpdateOwnerCommandHandlerTests
{
    private readonly Mock<IOwnersRepository> ownersRepositoryMock = new(MockBehavior.Strict);
    private readonly Mock<IMapper> mapperMock = new(MockBehavior.Strict);

    [TestMethod]
    public async Task Handle_WhenOwnerFound_ReturnsUpdatedDto()
    {
        var owner = Owner.Create("Old Name", null, null, "System").Value;
        var command = new UpdateOwnerCommand(owner.Id.ToString(), "New Name", "new@example.com", "+15551234567");
        var expected = new OwnerDto(owner.Id.ToString(), "", "New Name", "", "new@example.com", "+15551234567");

        ownersRepositoryMock.Setup(r => r.GetByIdAsync(owner.Id, It.IsAny<CancellationToken>())).ReturnsAsync(Result.Ok(owner));
        ownersRepositoryMock.Setup(r => r.UpdateAsync(owner, It.IsAny<CancellationToken>())).ReturnsAsync(Result.Ok(owner));
        mapperMock.Setup(m => m.Map<OwnerDto>(It.IsAny<object>())).Returns(expected);

        var handler = new UpdateOwnerCommandHandler(ownersRepositoryMock.Object, mapperMock.Object);
        var result = await handler.Handle(command, CancellationToken.None);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual("New Name", owner.Name);
        Assert.AreEqual(expected, result.Value);
    }

    [TestMethod]
    public async Task Handle_WhenOwnerNotFound_ReturnsFailure()
    {
        var ownerId = Ulid.NewUlid();
        ownersRepositoryMock.Setup(r => r.GetByIdAsync(ownerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail<Owner>("Owner not found."));

        var handler = new UpdateOwnerCommandHandler(ownersRepositoryMock.Object, mapperMock.Object);
        var result = await handler.Handle(new UpdateOwnerCommand(ownerId.ToString(), "Name", null, null), CancellationToken.None);

        Assert.IsTrue(result.IsFailed);
        ownersRepositoryMock.Verify(r => r.UpdateAsync(It.IsAny<Owner>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}

using CondoScope.Application.Common.Interfaces;
using CondoScope.Application.Common.Mapping;
using CondoScope.Application.MonthlyStatus;
using CondoScope.Application.MonthlyStatus.Queries.GetMonthlyStatus;
using CondoScope.Domain.Entities;
using FluentResults;
using Moq;

namespace CondoScope.Application.UnitTests.MonthlyStatus.Queries.GetMonthlyStatus;

[TestClass]
public class GetMonthlyStatusQueryHandlerTests
{
    private readonly Mock<IUnitsRepository> unitsRepositoryMock = new(MockBehavior.Strict);
    private readonly Mock<IMapper> mapperMock = new(MockBehavior.Strict);
    private readonly GetMonthlyStatusQueryHandler handler;

    public GetMonthlyStatusQueryHandlerTests()
    {
        handler = new GetMonthlyStatusQueryHandler(unitsRepositoryMock.Object, mapperMock.Object);
    }

    [TestMethod]
    public async Task Handle_WhenRepositorySucceeds_ReturnsMappedOwnerMonthlyStatusDTOs()
    {
        // Arrange
        var request = new GetMonthlyStatusQuery();
        var cancellationToken = CancellationToken.None;

        var unit1Result = Unit.Create("101", "123 Main St", true, "creator");
        var unit2Result = Unit.Create("102", "125 Main St", true, "creator");
        var units = new List<Unit> { unit1Result.Value, unit2Result.Value };

        unitsRepositoryMock
            .Setup(r => r.GetAllWithDetailsAsync(cancellationToken))
            .ReturnsAsync(Result.Ok<IReadOnlyList<Unit>>(units));

        var dto1 = new OwnerMonthlyStatusDto("101", "Owner1", new MonthlyPaymentStatus?[12]);
        var dto2 = new OwnerMonthlyStatusDto("102", "Owner2", new MonthlyPaymentStatus?[12]);
        var mappedDtos = new List<OwnerMonthlyStatusDto> { dto1, dto2 };

        mapperMock
            .Setup(m => m.Map<OwnerMonthlyStatusDto>(It.IsAny<System.Collections.IEnumerable>()))
            .Returns(mappedDtos);

        // Act
        var result = await handler.Handle(request, cancellationToken);

        // Assert
        Assert.IsTrue(result.IsSuccess);
        CollectionAssert.AreEqual(new[] { dto1, dto2 }, result.Value.ToList());
        unitsRepositoryMock.Verify(r => r.GetAllWithDetailsAsync(cancellationToken), Times.Once);
        mapperMock.Verify(m => m.Map<OwnerMonthlyStatusDto>(It.IsAny<System.Collections.IEnumerable>()), Times.Once);
    }

    [TestMethod]
    public async Task Handle_WhenRepositoryReturnsEmptyList_ReturnsEmptySuccessResult()
    {
        // Arrange
        var request = new GetMonthlyStatusQuery();
        var cancellationToken = CancellationToken.None;

        var units = new List<Unit>();
        unitsRepositoryMock
            .Setup(r => r.GetAllWithDetailsAsync(cancellationToken))
            .ReturnsAsync(Result.Ok<IReadOnlyList<Unit>>(units));

        mapperMock
            .Setup(m => m.Map<OwnerMonthlyStatusDto>(It.IsAny<System.Collections.IEnumerable>()))
            .Returns(new List<OwnerMonthlyStatusDto>());

        // Act
        var result = await handler.Handle(request, cancellationToken);

        // Assert
        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(0, result.Value.Count());
        unitsRepositoryMock.Verify(r => r.GetAllWithDetailsAsync(cancellationToken), Times.Once);
        mapperMock.Verify(m => m.Map<OwnerMonthlyStatusDto>(It.IsAny<System.Collections.IEnumerable>()), Times.Once);
    }
}

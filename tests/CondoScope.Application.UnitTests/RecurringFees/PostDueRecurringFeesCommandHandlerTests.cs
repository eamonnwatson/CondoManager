using CondoScope.Application.Common.Interfaces;
using CondoScope.Application.Common.Mapping;
using CondoScope.Application.FeeCharges;
using CondoScope.Application.RecurringFees.Commands;
using CondoScope.Application.Units;
using CondoScope.Domain.Entities;
using CondoScope.Domain.Enums;
using FluentResults;
using Moq;

namespace CondoScope.Application.UnitTests.RecurringFees;

[TestClass]
public class PostDueRecurringFeesCommandHandlerTests
{
    private static readonly DateOnly Jan1 = new(2027, 1, 1);
    private readonly Mock<IRecurringFeeRepository> repositoryMock = new(MockBehavior.Strict);
    private readonly Mock<IUnitsRepository> unitsRepositoryMock = new(MockBehavior.Strict);
    private readonly Unit unit = Unit.Create("101", "Address 1", true, "test").Value;

    private static RecurringFee CreateFee(string description) =>
        RecurringFee.Create(description, 250m, ChargeCategory.CondoFee, RecurrenceFrequency.Monthly, Jan1, null, null, "test").Value;

    private Task<Result<int>> Post(DateOnly today)
    {
        repositoryMock.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok<IReadOnlyList<RecurringFee>>([CreateFee("Condo Fees"), CreateFee("Reserve Fund")]));
        unitsRepositoryMock.Setup(r => r.GetAllWithCurrentOwnerAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok<IReadOnlyList<Unit>>([unit]));

        return new PostDueRecurringFeesCommandHandler(repositoryMock.Object, unitsRepositoryMock.Object)
            .Handle(new PostDueRecurringFeesCommand(today), CancellationToken.None);
    }

    [TestMethod]
    public async Task Handle_WhenFeesAreDue_SavesAllChargesTogetherAndReturnsCount()
    {
        repositoryMock.Setup(r => r.PostChargesAsync(It.Is<IReadOnlyCollection<FeeCharge>>(c => c.Count == 4), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok());

        var result = await Post(Jan1.AddMonths(1));

        Assert.AreEqual(4, result.Value);
        repositoryMock.Verify(r => r.PostChargesAsync(It.IsAny<IReadOnlyCollection<FeeCharge>>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task Handle_OneWeekBeforeTheDueDate_Posts()
    {
        repositoryMock.Setup(r => r.PostChargesAsync(It.Is<IReadOnlyCollection<FeeCharge>>(c => c.All(x => x.DueDate == Jan1)), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok());

        var result = await Post(Jan1.AddDays(-7));

        Assert.AreEqual(2, result.Value);
    }

    [TestMethod]
    public async Task Handle_MoreThanAWeekBeforeTheDueDate_DoesNotSave()
    {
        var result = await Post(Jan1.AddDays(-8));

        Assert.AreEqual(0, result.Value);
    }

    [TestMethod]
    public void FeeChargeMapper_MapsRecurringFeeId()
    {
        var fee = CreateFee("Condo Fees");
        var mapper = Mapper.Build(m =>
        {
            new FeeChargeMapper().RegisterMaps(m);
            new UnitMapper().RegisterMaps(m);
        });

        var dto = mapper.Map<FeeChargeDto>(fee.PostDue(Jan1, [unit], "test").Single());

        Assert.AreEqual(fee.Id.ToString(), dto.RecurringFeeId);
    }
}

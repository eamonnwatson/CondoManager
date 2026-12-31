using CondoScope.Application.Common.Interfaces;
using CondoScope.Application.Common.Mapping;
using CondoScope.Application.FeeCharges;
using CondoScope.Application.RecurringFees;
using CondoScope.Application.RecurringFees.Commands;
using CondoScope.Domain.Entities;
using CondoScope.Domain.Enums;
using FluentResults;
using Moq;

namespace CondoScope.Application.UnitTests.RecurringFees;

[TestClass]
public class RecurringFeeHandlerTests
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.Today);
    private readonly Mock<IRecurringFeeRepository> repositoryMock = new(MockBehavior.Strict);

    private static CreateRecurringFeeCommand CreateCommand(DateOnly startDate, string? unitId = null) =>
        new("Condo Fees", 250m, ChargeCategory.CondoFee, RecurrenceFrequency.Monthly, startDate, null, unitId);

    private static RecurringFee CreateFee() =>
        RecurringFee.Create("Condo Fees", 250m, ChargeCategory.CondoFee, RecurrenceFrequency.Monthly, Today, null, null, "test").Value;

    [TestMethod]
    public async Task Create_WithOneUnit_SavesFeeForThatUnit()
    {
        var unitId = Ulid.NewUlid();
        RecurringFee? saved = null;
        repositoryMock.Setup(r => r.AddAsync(It.IsAny<RecurringFee>(), It.IsAny<CancellationToken>()))
            .Callback<RecurringFee, CancellationToken>((fee, _) => saved = fee)
            .ReturnsAsync(Result.Ok());

        var result = await new CreateRecurringFeeCommandHandler(repositoryMock.Object)
            .Handle(CreateCommand(Today, unitId.ToString()), CancellationToken.None);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(unitId, saved!.UnitId);
    }

    [TestMethod]
    public async Task Create_WhenFirstChargeIsOverAYearAgo_FailsWithoutSaving()
    {
        var result = await new CreateRecurringFeeCommandHandler(repositoryMock.Object)
            .Handle(CreateCommand(Today.AddYears(-1).AddDays(-1)), CancellationToken.None);

        Assert.IsTrue(result.IsFailed);
    }

    [TestMethod]
    public async Task Update_WhenFound_SavesNewAmount()
    {
        var fee = CreateFee();
        repositoryMock.Setup(r => r.GetByIdAsync(fee.Id, It.IsAny<CancellationToken>())).ReturnsAsync(Result.Ok(fee));
        repositoryMock.Setup(r => r.UpdateAsync(fee, Today, It.IsAny<CancellationToken>())).ReturnsAsync(Result.Ok());

        var result = await new UpdateRecurringFeeCommandHandler(repositoryMock.Object).Handle(
            new UpdateRecurringFeeCommand(fee.Id.ToString(), "Condo Fees", 275m, fee.Category, fee.Frequency, fee.StartDate, null, null),
            CancellationToken.None);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(275m, fee.Amount);
    }

    [TestMethod]
    public async Task Delete_WhenFound_Deletes()
    {
        var fee = CreateFee();
        repositoryMock.Setup(r => r.GetByIdAsync(fee.Id, It.IsAny<CancellationToken>())).ReturnsAsync(Result.Ok(fee));
        repositoryMock.Setup(r => r.DeleteAsync(fee, Today, It.IsAny<CancellationToken>())).ReturnsAsync(Result.Ok());

        var result = await new DeleteRecurringFeeCommandHandler(repositoryMock.Object)
            .Handle(new DeleteRecurringFeeCommand(fee.Id.ToString()), CancellationToken.None);

        Assert.IsTrue(result.IsSuccess);
        repositoryMock.VerifyAll();
    }

    [TestMethod]
    public void Mapper_MapsRecurringFeeToDto()
    {
        var fee = CreateFee();
        var mapper = Mapper.Build(m => new RecurringFeeMapper().RegisterMaps(m));

        var dto = mapper.Map<RecurringFeeDto>(fee);

        Assert.AreEqual(fee.Id.ToString(), dto.Id);
        Assert.AreEqual(Today, dto.NextChargeDate);
        Assert.IsNull(dto.UnitId);
        Assert.IsFalse(dto.HasPosted);
        Assert.IsFalse(dto.IsEnded);
    }

    [TestMethod]
    [DataRow(-3, "Tomorrow,Next month", DisplayName = "A last day in the past never takes back a charge already due")]
    [DataRow(0, "Tomorrow,Next month")]
    [DataRow(1, "Next month")]
    public void UpcomingChargesAfter_ReturnsThisFeesChargesNotDueAndAfterTheLastDay(int lastDayOffset, string expected)
    {
        var dto = new RecurringFeeDto("fee", "Condo Fees", 250m, ChargeCategory.CondoFee, RecurrenceFrequency.Monthly, Today, null, null, null, Today, true);
        FeeChargeDto Charge(string description, DateOnly dueDate, string? recurringFeeId = "fee") =>
            new("id", dueDate, description, 250m, ChargeCategory.CondoFee, ChargeScope.AllUnits, [], recurringFeeId);

        var upcoming = dto.UpcomingChargesAfter(Today.AddDays(lastDayOffset), Today,
        [
            Charge("Next month", Today.AddDays(31)),
            Charge("Tomorrow", Today.AddDays(1)),
            Charge("Today", Today),
            Charge("One-time", Today.AddDays(1), null)
        ]);

        Assert.AreEqual(expected, string.Join(",", upcoming.Select(c => c.Description)));
    }
}

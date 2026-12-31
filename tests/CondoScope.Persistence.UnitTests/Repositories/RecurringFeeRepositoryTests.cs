using CondoScope.Domain.Entities;
using CondoScope.Domain.Enums;
using CondoScope.Persistence.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CondoScope.Persistence.UnitTests.Repositories;

[TestClass]
public class RecurringFeeRepositoryTests
{
    private static readonly DateOnly Jan1 = new(2027, 1, 1);

    private SqliteConnection connection = null!;
    private AppDbContext first = null!;
    private AppDbContext second = null!;
    private Ulid feeId;

    [TestInitialize]
    public async Task Setup()
    {
        connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        first = CreateContext();
        second = CreateContext();
        first.Database.EnsureCreated();

        var fee = RecurringFee.Create("Condo Fees", 250m, ChargeCategory.CondoFee, RecurrenceFrequency.Monthly, Jan1, null, null, "test").Value;
        first.AddRange(Unit.Create("101", "Address 1", true, "test").Value, fee);
        await first.SaveChangesAsync();
        feeId = fee.Id;
    }

    [TestCleanup]
    public void Cleanup()
    {
        first.Dispose();
        second.Dispose();
        connection.Dispose();
    }

    private AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);

    private static async Task<FluentResults.Result> PostJanuary(AppDbContext context, RecurringFee fee) =>
        await new RecurringFeeRepository(context).PostChargesAsync(
            fee.PostDue(Jan1, await context.Units.ToListAsync(), "test"), CancellationToken.None);

    private async Task<RecurringFee> Load(AppDbContext context) =>
        (await new RecurringFeeRepository(context).GetByIdAsync(feeId, CancellationToken.None)).Value;

    [TestMethod]
    public async Task PostChargesAsync_WhenTwoContextsPostTheSameMonth_BillsItOnce()
    {
        var firstFee = await Load(first);
        var secondFee = await Load(second);

        var posted = await PostJanuary(first, firstFee);
        var repeated = await PostJanuary(second, secondFee);

        Assert.IsTrue(posted.IsSuccess);
        Assert.IsTrue(repeated.IsFailed);
        Assert.AreEqual(1, await first.FeeCharges.CountAsync());
        Assert.IsEmpty(second.ChangeTracker.Entries());
    }

    [TestMethod]
    public async Task GetByIdAsync_WhenAnotherContextHasPosted_ReturnsCurrentValues()
    {
        await Load(second);
        await PostJanuary(first, await Load(first));

        Assert.AreEqual(Jan1.AddMonths(1), (await Load(second)).NextChargeDate);
    }

    [TestMethod]
    public async Task GetAllAsync_WhenAnotherContextHasPosted_ReturnsCurrentValues()
    {
        var repository = new RecurringFeeRepository(second);
        await repository.GetAllAsync(CancellationToken.None);
        await PostJanuary(first, await Load(first));

        var fees = await repository.GetAllAsync(CancellationToken.None);

        Assert.AreEqual(Jan1.AddMonths(1), fees.Value.Single().NextChargeDate);
    }

    [TestMethod]
    public async Task DeleteAsync_KeepsChargesAlreadyDue()
    {
        var fee = await Load(first);
        await PostJanuary(first, fee);

        var result = await new RecurringFeeRepository(first).DeleteAsync(fee, Jan1, CancellationToken.None);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(0, await second.RecurringFees.CountAsync());
        Assert.AreEqual(feeId, (await second.FeeCharges.SingleAsync()).RecurringFeeId);
    }

    [TestMethod]
    public async Task DeleteAsync_RemovesChargesPostedEarly()
    {
        var fee = await Load(first);
        await PostJanuary(first, fee);

        await new RecurringFeeRepository(first).DeleteAsync(fee, Jan1.AddDays(-1), CancellationToken.None);

        Assert.AreEqual(0, await second.FeeCharges.CountAsync());
    }

    [TestMethod]
    [DataRow("2027-01-28", "2027-01-31", "2027-01-01", DisplayName = "February is not due and falls after the end")]
    [DataRow("2027-02-01", "2027-01-31", "2027-01-01,2027-02-01", DisplayName = "February is already due")]
    [DataRow("2027-01-28", "2027-02-01", "2027-01-01,2027-02-01", DisplayName = "February falls on the last day")]
    [DataRow("2027-01-28", null, "2027-01-01,2027-02-01", DisplayName = "No end date")]
    public async Task UpdateAsync_RemovesOnlyChargesNotDueThatFallAfterTheEnd(string today, string? endDate, string expected)
    {
        var fee = await Load(first);
        await new RecurringFeeRepository(first).PostChargesAsync(
            fee.PostDue(new DateOnly(2027, 2, 1), await first.Units.ToListAsync(), "test"), CancellationToken.None);
        fee.Update(fee.Description, 250m, fee.Category, fee.Frequency, fee.StartDate, endDate is null ? null : DateOnly.Parse(endDate), null, "test");

        var result = await new RecurringFeeRepository(first).UpdateAsync(fee, DateOnly.Parse(today), CancellationToken.None);

        Assert.IsTrue(result.IsSuccess);
        var dueDates = await second.FeeCharges.OrderBy(fc => fc.DueDate).Select(fc => fc.DueDate).ToListAsync();
        Assert.AreEqual(expected, string.Join(",", dueDates.Select(d => d.ToString("yyyy-MM-dd"))));
    }
}

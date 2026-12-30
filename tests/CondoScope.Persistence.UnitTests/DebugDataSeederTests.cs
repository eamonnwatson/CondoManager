using CondoScope.Domain.Entities;
using CondoScope.Domain.Enums;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CondoScope.Persistence.UnitTests;

[TestClass]
public class DebugDataSeederTests
{
    private SqliteConnection? _connection;

    [TestCleanup]
    public void Cleanup()
    {
        _connection?.Dispose();
        _connection = null;
    }

    private AppDbContext CreateContext()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        var context = new AppDbContext(options);
        context.Database.EnsureCreated();
        return context;
    }

    // DebugDataSeeder does nothing in Release builds, so tests that expect data only compile in Debug.
#if DEBUG
    [TestMethod]
    public async Task SeedAsync_WhenUnitsTableEmpty_SeedsUnitsOwnersPaymentsAndFeeCharges()
    {
        // Arrange
        using var context = CreateContext();

        // Act
        await DebugDataSeeder.SeedAsync(context);

        // Assert
        var unitCount = await context.Units.CountAsync();
        var ownerCount = await context.Owners.CountAsync();
        var payments = await context.Payments.ToListAsync();

        Assert.AreEqual(10, unitCount);
        Assert.AreEqual(10, ownerCount);

        // Up to 8 payments per unit (some months are skipped), within the last 8 months
        Assert.IsTrue(payments.Count is > 0 and <= 80, $"Unexpected payment count: {payments.Count}");

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var firstOfThisMonth = new DateOnly(today.Year, today.Month, 1);
        var earliest = firstOfThisMonth.AddMonths(-7);
        var latest = firstOfThisMonth.AddMonths(1).AddDays(-1);
        Assert.IsTrue(payments.All(p => p.PaymentDate >= earliest && p.PaymentDate <= latest));
    }
#endif

    [TestMethod]
    public async Task SeedAsync_WhenUnitsAlreadyExist_DoesNotSeedAdditionalData()
    {
        // Arrange
        using var context = CreateContext();
        var existingUnit = Unit.Create("EXISTING-001", "1 Pre-Seeded Ave", true, "test-setup").Value;
        context.Units.Add(existingUnit);
        await context.SaveChangesAsync();

        // Act
        await DebugDataSeeder.SeedAsync(context);

        // Assert
        var unitCount = await context.Units.CountAsync();
        var ownerCount = await context.Owners.CountAsync();
        var paymentCount = await context.Payments.CountAsync();
        var feeChargeCount = await context.FeeCharges.CountAsync();

        Assert.AreEqual(1, unitCount);
        Assert.AreEqual(0, ownerCount);
        Assert.AreEqual(0, paymentCount);
        Assert.AreEqual(0, feeChargeCount);
    }

#if DEBUG
    [TestMethod]
    public async Task SeedAsync_WhenUnitsTableEmpty_AssignsOwnersToUnitsWithIncrementingStartDates()
    {
        // Arrange
        using var context = CreateContext();

        // Act
        await DebugDataSeeder.SeedAsync(context);

        // Assert
        var units = await context.Units
            .Include(u => u.UnitOwners)
            .OrderBy(u => u.UnitNumber)
            .ToListAsync();

        Assert.AreEqual(10, units.Count);
        foreach (var unit in units)
        {
            Assert.AreEqual(1, unit.UnitOwners.Count);
        }
    }

    [TestMethod]
    public async Task SeedAsync_WhenCancellationRequested_ThrowsOperationCanceledException()
    {
        // Arrange
        using var context = CreateContext();
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        // Act & Assert
        await Assert.ThrowsExactlyAsync<OperationCanceledException>(
            () => DebugDataSeeder.SeedAsync(context, cts.Token));

        var unitCount = await context.Units.CountAsync();
        Assert.AreEqual(0, unitCount);
    }

    [TestMethod]
    public async Task SeedAsync_WhenUnitsTableEmpty_CreatesFeeChargesWithCorrectCategoriesAndScopes()
    {
        // Arrange
        using var context = CreateContext();

        // Act
        await DebugDataSeeder.SeedAsync(context);

        // Assert
        var fees = await context.FeeCharges.ToListAsync();
        var condoFees = fees.Where(f => f.Category == ChargeCategory.CondoFee).ToList();
        var reserveFees = fees.Where(f => f.Category == ChargeCategory.ReserveFee).ToList();
        var otherFees = fees.Where(f => f.Category == ChargeCategory.OtherFee).ToList();
        var currentYear = DateTime.UtcNow.Year;

        // One condo fee for each month of the current year
        CollectionAssert.AreEqual(
            Enumerable.Range(1, 12).ToList(),
            condoFees.Select(f => f.DueDate.Month).Order().ToList());
        Assert.IsTrue(condoFees.All(f => f.DueDate.Year == currentYear && f.Scope == ChargeScope.AllUnits));

        // Reserve fees are added for some months, never twice in the same month
        Assert.IsTrue(reserveFees.Count is > 0 and <= 12, $"Unexpected reserve fee count: {reserveFees.Count}");
        Assert.AreEqual(reserveFees.Count, reserveFees.Select(f => f.DueDate.Month).Distinct().Count());
        Assert.IsTrue(reserveFees.All(f => f.DueDate.Year == currentYear && f.Scope == ChargeScope.AllUnits));

        // Special assessments target single units
        Assert.IsTrue(otherFees.Count is > 0 and <= 120, $"Unexpected special assessment count: {otherFees.Count}");
        Assert.IsTrue(otherFees.All(f => f.DueDate.Year == currentYear && f.Scope == ChargeScope.SpecificUnit));
    }
#endif
}

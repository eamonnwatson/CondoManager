using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace CondoScope.Persistence.IntegrationTests;

[TestClass]
public class MigrationTests
{
    [TestMethod]
    public async Task Migrate_FromInitialCreateWithData_KeepsChargesAndUnitLinks()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        using var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);

        await context.GetService<IMigrator>().MigrateAsync("InitialCreate");
        await context.Database.ExecuteSqlRawAsync("""
            INSERT INTO Units (Id, UnitNumber, Address, IsActive, CreatedAtUtc, CreatedBy)
            VALUES ('01ARZ3NDEKTSV4RRFFQ69G5FAV', '101', 'Address 1', 1, '2026-01-01 00:00:00', 'test');
            INSERT INTO FeeCharges (Id, DueDate, Description, Category, Scope, Amount, CreatedAtUtc, CreatedBy)
            VALUES ('01ARZ3NDEKTSV4RRFFQ69G5FAW', '2026-12-01', 'December Condo Fees', 'CondoFee', 'AllUnits', '250.0', '2026-01-01 00:00:00', 'test');
            INSERT INTO FeeChargeUnits (FeeChargeId, UnitId)
            VALUES ('01ARZ3NDEKTSV4RRFFQ69G5FAW', '01ARZ3NDEKTSV4RRFFQ69G5FAV');
            """);

        await context.Database.MigrateAsync();

        var charge = await context.FeeCharges.Include(fc => fc.Units).SingleAsync();
        Assert.AreEqual("December Condo Fees", charge.Description);
        Assert.AreEqual(250m, charge.Amount);
        Assert.AreEqual("101", charge.Units.Single().UnitNumber);
        Assert.IsNull(charge.RecurringFeeId);
        Assert.AreEqual(0, await context.RecurringFees.CountAsync());
    }

    [TestMethod]
    public async Task Migrate_FromAddRecurringFeesWithData_KeepsPaymentsUnassigned()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        using var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);

        await context.GetService<IMigrator>().MigrateAsync("AddRecurringFees");
        await context.Database.ExecuteSqlRawAsync("""
            INSERT INTO Units (Id, UnitNumber, Address, IsActive, CreatedAtUtc, CreatedBy)
            VALUES ('01ARZ3NDEKTSV4RRFFQ69G5FAV', '101', 'Address 1', 1, '2026-01-01 00:00:00', 'test');
            INSERT INTO Payments (Id, UnitId, PaymentDate, Amount, Method, CreatedAtUtc, CreatedBy)
            VALUES ('01ARZ3NDEKTSV4RRFFQ69G5FAX', '01ARZ3NDEKTSV4RRFFQ69G5FAV', '2026-12-01', '250.0', 'Cheque', '2026-01-01 00:00:00', 'test');
            """);

        await context.Database.MigrateAsync();

        var payment = await context.Payments.SingleAsync();
        Assert.AreEqual(250m, payment.Amount);
        Assert.IsNull(payment.OwnerId);
    }
}

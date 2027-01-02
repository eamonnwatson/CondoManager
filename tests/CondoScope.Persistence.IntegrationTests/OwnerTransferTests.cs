using CondoScope.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CondoScope.Persistence.IntegrationTests;

[TestClass]
public class OwnerTransferTests
{
    /// <summary>Saves a unit owned by Seller from 2025-01-01, then clears the tracker so the next read is fresh.</summary>
    private static void AddSellersUnit(AppDbContext context)
    {
        var unit = Unit.Create("101", "Address", true, "t").Value;
        var seller = Owner.Create("Seller", null, null, "t").Value;
        unit.AssignOwner(seller, new DateOnly(2025, 1, 1), "t");
        context.AddRange(unit, seller);
        context.SaveChanges();
        context.ChangeTracker.Clear();
    }

    private static Unit LoadUnit(AppDbContext context) =>
        context.Units.Include(u => u.UnitOwners).ThenInclude(uo => uo.Owner).Single();

    private static async Task<Owner> SellAsync(AppDbContext context)
    {
        var buyer = Owner.Create("Buyer", null, null, "t").Value;
        Assert.IsTrue(LoadUnit(context).AssignOwner(buyer, new DateOnly(2026, 6, 1), "t").IsSuccess);
        await context.AddAsync(buyer);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        return buyer;
    }

    [TestMethod]
    public async Task Sell_ClosesSellerAndOpensBuyer()
    {
        var (context, connection) = SqliteTestDbContextFactory.Create();
        using (connection)
        using (context)
        {
            AddSellersUnit(context);
            await SellAsync(context);

            var rows = context.UnitOwners.AsNoTracking().ToList().OrderBy(uo => uo.EffectiveFrom).ToList();
            Assert.HasCount(2, rows);
            Assert.AreEqual(new DateOnly(2026, 6, 1), rows[0].EffectiveTo);
            Assert.IsNull(rows[1].EffectiveTo);
        }
    }

    // A Blazor tab keeps one DbContext, so a list page (current owner only) is often read before the full unit.
    [TestMethod]
    public async Task CurrentOwner_AfterCurrentOnlyReadThenFullRead_IsTheBuyer()
    {
        var (context, connection) = SqliteTestDbContextFactory.Create();
        using (connection)
        using (context)
        {
            AddSellersUnit(context);
            await SellAsync(context);
            _ = context.Units.Include(u => u.UnitOwners.Where(uo => uo.EffectiveTo == null)).ThenInclude(uo => uo.Owner).ToList();

            Assert.AreEqual("Buyer", LoadUnit(context).CurrentOwner!.Name);
        }
    }

    [TestMethod]
    public async Task DeletingTheBuyer_GivesTheUnitBackToTheSeller()
    {
        var (context, connection) = SqliteTestDbContextFactory.Create();
        using (connection)
        using (context)
        {
            AddSellersUnit(context);
            var buyerId = (await SellAsync(context)).Id;

            // Same order as DeleteOwnerCommandHandler: load the owner, release, then delete.
            var buyer = context.Owners.Include(o => o.UnitOwner).Single(o => o.Id == buyerId);
            Assert.IsTrue(LoadUnit(context).ReleaseOwner(buyer.Id, "t").IsSuccess);
            context.Remove(buyer.UnitOwner!);
            context.Remove(buyer);
            await context.SaveChangesAsync();
            context.ChangeTracker.Clear();

            var unit = LoadUnit(context);
            Assert.AreEqual("Seller", unit.CurrentOwner!.Name);
            Assert.IsNull(unit.UnitOwners.Single().EffectiveTo);
        }
    }
}

using System.Reflection;
using CondoScope.Domain.Enums;
using DomainEntities = CondoScope.Domain.Entities;

namespace CondoScope.Domain.UnitTests.Entities;

[TestClass]
public class UnitAccountTests
{
    private static readonly DateOnly Closing = new(2027, 3, 15);

    private readonly DomainEntities.Unit unit = DomainEntities.Unit.Create("101", "Address", true, "t").Value;

    private DomainEntities.Owner Assign(string name, DateOnly from)
    {
        var owner = DomainEntities.Owner.Create(name, null, null, "t").Value;
        Assert.IsTrue(unit.AssignOwner(owner, from, "t").IsSuccess);
        return owner;
    }

    // Unit's collections are only populated by EF, so tests fill the backing fields directly.
    private void Add<T>(string field, T item) =>
        ((List<T>)typeof(DomainEntities.Unit).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(unit)!).Add(item);

    private DomainEntities.FeeCharge Charge(DateOnly due)
    {
        var charge = DomainEntities.FeeCharge.Create(100m, due, "Fee", ChargeCategory.CondoFee, ChargeScope.SpecificUnit, unit, "t").Value;
        Add("feeCharges", charge);
        return charge;
    }

    private DomainEntities.Payment Pay(DateOnly date, DomainEntities.Owner? owner = null)
    {
        var payment = DomainEntities.Payment.Create(date, unit, 100m, PaymentMethod.ETransfer, null, null, "t").Value;
        payment.AssignToOwner(owner?.Id);
        Add("payments", payment);
        return payment;
    }

    [TestMethod]
    public void NoOwner_OneAccountHoldsEverything()
    {
        var charge = Charge(Closing);

        var account = unit.Accounts().Single();

        Assert.IsNull(account.Owner);
        Assert.IsTrue(account.IsCurrent);
        CollectionAssert.AreEqual(new[] { charge }, account.FeeCharges.ToList());
    }

    [TestMethod]
    public void OneOwner_AlsoGetsWhatWasDatedBeforeTheyWereEntered()
    {
        Assign("Seller", new DateOnly(2027, 1, 1));
        Charge(new DateOnly(2026, 6, 1));
        Pay(new DateOnly(2026, 6, 1));

        var account = unit.Accounts().Single();

        Assert.HasCount(1, account.FeeCharges);
        Assert.HasCount(1, account.Payments);
    }

    [TestMethod]
    public void Charges_SplitOnTheClosingDate()
    {
        Assign("Seller", new DateOnly(2025, 1, 1));
        Assign("Buyer", Closing);
        var before = Charge(Closing.AddDays(-1));
        var onTheDay = Charge(Closing);

        var accounts = unit.Accounts();

        Assert.AreEqual("Seller", accounts[0].Owner!.Name);
        Assert.AreEqual(Closing, accounts[0].To);
        CollectionAssert.AreEqual(new[] { before }, accounts[0].FeeCharges.ToList());
        CollectionAssert.AreEqual(new[] { onTheDay }, accounts[1].FeeCharges.ToList());
        Assert.IsTrue(accounts[1].IsCurrent);
    }

    [TestMethod]
    public void Payments_GoByDateUnlessAnOwnerIsNamed()
    {
        var seller = Assign("Seller", new DateOnly(2025, 1, 1));
        Assign("Buyer", Closing);
        var buyers = Pay(Closing.AddDays(10));
        var sellersLate = Pay(Closing.AddDays(10), seller);

        var accounts = unit.Accounts();

        CollectionAssert.AreEqual(new[] { sellersLate }, accounts[0].Payments.ToList());
        CollectionAssert.AreEqual(new[] { buyers }, accounts[1].Payments.ToList());
    }

    [TestMethod]
    public void Payment_NamingSomeoneWhoNeverOwnedTheUnit_GoesByDate()
    {
        Assign("Seller", new DateOnly(2025, 1, 1));
        Assign("Buyer", Closing);
        var stranger = DomainEntities.Owner.Create("Gone", null, null, "t").Value;
        var payment = Pay(Closing.AddDays(-5), stranger);

        CollectionAssert.AreEqual(new[] { payment }, unit.Accounts()[0].Payments.ToList());
    }

    [TestMethod]
    public void ReleaseOwner_BuyerWithPaymentsMarkedAsTheirs_IsRefusedAndNothingChanges()
    {
        Assign("Seller", new DateOnly(2025, 1, 1));
        var buyer = Assign("Buyer", Closing);
        var payment = Pay(Closing.AddDays(-5), buyer);

        var result = unit.ReleaseOwner(buyer.Id, "t");

        Assert.IsTrue(result.IsFailed);
        Assert.Contains("2027-03-10", result.Errors[0].Message);
        Assert.AreEqual(buyer.Id, payment.OwnerId);
        Assert.AreEqual(Closing, unit.UnitOwners.Single(uo => uo.Owner.Name == "Seller").EffectiveTo);
    }

    [TestMethod]
    public void ReleaseOwner_OnlyOwner_UnmarksTheirPayments()
    {
        var owner = Assign("Seller", new DateOnly(2025, 1, 1));
        var payment = Pay(Closing, owner);

        Assert.IsTrue(unit.ReleaseOwner(owner.Id, "t").IsSuccess);
        Assert.IsNull(payment.OwnerId);
    }

    [TestMethod]
    public void ReleaseOwner_FormerOwner_IsRefused()
    {
        var seller = Assign("Seller", new DateOnly(2025, 1, 1));
        Assign("Buyer", Closing);

        Assert.IsTrue(unit.ReleaseOwner(seller.Id, "t").IsFailed);
    }

    [TestMethod]
    public void ReleaseOwner_LatestOwner_GivesTheUnitBack()
    {
        Assign("Seller", new DateOnly(2025, 1, 1));
        var buyer = Assign("Buyer", Closing);

        Assert.IsTrue(unit.ReleaseOwner(buyer.Id, "t").IsSuccess);
        Assert.IsNull(unit.UnitOwners.Single(uo => uo.Owner.Name == "Seller").EffectiveTo);
    }

    [TestMethod]
    public void ReleaseOwner_OnlyOwner_IsAllowed()
    {
        var owner = Assign("Seller", new DateOnly(2025, 1, 1));

        Assert.IsTrue(unit.ReleaseOwner(owner.Id, "t").IsSuccess);
    }
}

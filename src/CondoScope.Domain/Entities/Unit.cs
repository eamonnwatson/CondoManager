using CondoScope.Domain.Common;
using CondoScope.Domain.Enums;
using CondoScope.Domain.Errors;
using FluentResults;

namespace CondoScope.Domain.Entities;

public class Unit : BaseAuditableEntity
{
    private Unit()
    {
        UnitNumber = null!;
        Address = null!;
    }

    private Unit(string unitNumber, string address, bool isActive, DateTime createdAt, string createdBy)
        : base(Ulid.NewUlid(), createdAt, createdBy)
    {
        UnitNumber = unitNumber;
        Address = address;
        IsActive = isActive;
    }

    public string UnitNumber { get; private set; }
    public string Address { get; private set; }
    public bool IsActive { get; private set; }

    private readonly List<UnitOwner> unitOwners = [];
    public IReadOnlyCollection<UnitOwner> UnitOwners => unitOwners.AsReadOnly();
    // EF fills the list in load order, not date order, so the last item is not necessarily the newest.
    private UnitOwner? LatestOwnership => unitOwners.MaxBy(uo => uo.EffectiveFrom);
    public Owner? CurrentOwner => LatestOwnership?.Owner;

    private readonly List<Payment> payments = [];
    public IReadOnlyCollection<Payment> Payments => payments.AsReadOnly();

    private readonly List<FeeCharge> feeCharges = [];
    public IReadOnlyCollection<FeeCharge> FeeCharges => feeCharges.AsReadOnly();

    public static Result<Unit> Create(string unitNumber, string address, bool isActive, string createdBy)
    {
        return new Unit(unitNumber, address, isActive, DateTime.UtcNow, createdBy);
    }

    public void UpdateDetails(string unitNumber, string address, string modifiedBy)
    {
        UnitNumber = unitNumber;
        Address = address;
        LastModifiedAtUtc = DateTime.UtcNow;
        LastModifiedBy = modifiedBy;
    }

    /// <summary>Also drops the unit from shared charges that are not due yet. Needs FeeCharges loaded.</summary>
    public void Deactivate(string modifiedBy)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        feeCharges.RemoveAll(fc => fc.Scope == ChargeScope.AllUnits && fc.DueDate > today);

        IsActive = false;
        LastModifiedAtUtc = DateTime.UtcNow;
        LastModifiedBy = modifiedBy;
    }

    public Result AssignOwner(Owner owner, DateOnly effectiveDate, string assignedBy)
    {
        if (owner.UnitOwner is not null && owner.UnitOwner.UnitId != Id)
            return Result.Fail(new OwnerAlreadyAssigned(owner.Id, owner.UnitOwner.UnitId));

        if (LatestOwnership is { } lastOwner)
        {
            if (lastOwner.EffectiveFrom >= effectiveDate)
                return Result.Fail(new InvalidEffectiveDate(effectiveDate));

            if (lastOwner.EffectiveTo is null)
            {
                lastOwner.EffectiveTo = effectiveDate;
                lastOwner.LastModifiedBy = assignedBy;
                lastOwner.LastModifiedAtUtc = DateTime.UtcNow;
            }
        }

        var unitOwner = new UnitOwner(this, owner, effectiveDate, null, DateTime.UtcNow, assignedBy);
        unitOwners.Add(unitOwner);
        owner.SetUnitOwner(unitOwner);

        return Result.Ok();
    }

    /// <summary>
    /// Splits charges and payments between the unit's owners, oldest first. Needs UnitOwners (with Owner),
    /// FeeCharges and Payments loaded. A charge is the owner's if it fell due while they had the unit. A payment
    /// goes to the owner named on it, otherwise to whoever had the unit on the payment date.
    /// </summary>
    public IReadOnlyList<UnitAccount> Accounts()
    {
        var owners = unitOwners.OrderBy(uo => uo.EffectiveFrom).ToList();
        if (owners.Count == 0)
            return [new UnitAccount(this, null, DateOnly.MinValue, null, [.. feeCharges], [.. payments])];

        // The first owner also takes anything dated before they were entered, so no money is ever left over.
        int IndexOn(DateOnly date) => Math.Max(0, owners.FindLastIndex(uo => uo.EffectiveFrom <= date));
        int IndexPaidBy(Payment payment)
        {
            var named = owners.FindIndex(uo => uo.OwnerId == payment.OwnerId);
            return named >= 0 ? named : IndexOn(payment.PaymentDate);
        }

        var charged = feeCharges.ToLookup(fc => IndexOn(fc.DueDate));
        var paid = payments.ToLookup(IndexPaidBy);

        return owners.Select((uo, i) => new UnitAccount(this, uo.Owner,
                i == 0 ? DateOnly.MinValue : uo.EffectiveFrom,
                i == owners.Count - 1 ? null : owners[i + 1].EffectiveFrom,
                [.. charged[i]], [.. paid[i]]))
            .ToList();
    }

    /// <summary>
    /// Call before deleting an owner. Deleting the latest owner undoes the transfer; an earlier owner cannot be
    /// deleted, because their charges and payments would move to someone else.
    /// </summary>
    public Result ReleaseOwner(Ulid ownerId, string releasedBy)
    {
        var owners = unitOwners.OrderBy(uo => uo.EffectiveFrom).ToList();
        var index = owners.FindIndex(uo => uo.OwnerId == ownerId);
        if (index >= 0 && index < owners.Count - 1)
            return Result.Fail("This owner has since sold the unit. Their history has to stay, so they cannot be deleted.");

        // Deleting a buyer must not quietly lose who paid: re-entering them later would hand that money to the seller.
        var named = payments.Where(p => p.OwnerId == ownerId).OrderBy(p => p.PaymentDate).ToList();
        if (index > 0 && named.Count > 0)
        {
            var list = string.Join(", ", named.Select(p => $"{p.Amount:C2} on {p.PaymentDate:yyyy-MM-dd}"));
            return Result.Fail($"Payments are marked as this owner's ({list}). Clear Whose Payment on them on the Payments page, then delete.");
        }

        // With a single owner the mark changes nothing, so drop it rather than keep an id that points nowhere.
        foreach (var payment in named)
            payment.AssignToOwner(null);

        if (index > 0)
        {
            var previous = owners[index - 1];
            previous.EffectiveTo = null;
            previous.LastModifiedBy = releasedBy;
            previous.LastModifiedAtUtc = DateTime.UtcNow;
        }

        return Result.Ok();
    }
}

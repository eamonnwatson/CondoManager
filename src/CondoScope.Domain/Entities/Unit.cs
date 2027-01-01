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
}

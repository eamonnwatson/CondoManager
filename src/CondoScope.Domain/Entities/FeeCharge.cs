using CondoScope.Domain.Common;
using CondoScope.Domain.Enums;
using FluentResults;
using System.Globalization;

namespace CondoScope.Domain.Entities;

public class FeeCharge : BaseAuditableEntity
{
    private readonly List<Unit> units = [];

    private FeeCharge()
    {
        Description = null!;
    }

    private FeeCharge(decimal amount, DateOnly dueDate, string description, ChargeCategory category, ChargeScope scope,
                      DateTime createdAt, string createdBy) : base(Ulid.NewUlid(), createdAt, createdBy)
    {
        DueDate = dueDate;
        Description = description;
        Category = category;
        Scope = scope;
        Amount = amount;
    }

    public DateOnly DueDate { get; set; }
    public string Description { get; set; }
    public ChargeCategory Category { get; set; }
    public ChargeScope Scope { get; set; }
    public decimal Amount { get; set; }

    /// <summary>The recurring fee that posted this charge. Kept even if that recurring fee is later deleted.</summary>
    public Ulid? RecurringFeeId { get; private set; }

    /// <summary>The scheduled date this charge was posted for. Unlike DueDate, editing the charge does not move it.</summary>
    public DateOnly? OccurrenceDate { get; private set; }

    public IReadOnlyCollection<Unit> Units => units.AsReadOnly();

    public static Result<FeeCharge> Create(decimal amount, DateOnly dueDate, string description, ChargeCategory category, ChargeScope scope,
        Unit? unit, string createdBy, IReadOnlyCollection<Unit>? allUnits = null)
    {
        var feeCharge = new FeeCharge(amount, dueDate, description, category, scope, DateTime.UtcNow, createdBy);

        if (scope == ChargeScope.SpecificUnit)
        {
            if (unit is null)
                return Result.Fail("A specific unit fee charge must have an assigned unit.");

            feeCharge.units.Add(unit);
            return feeCharge;
        }

        feeCharge.units.AddRange((allUnits ?? []).Where(u => u.IsActive).DistinctBy(u => u.Id));
        if (feeCharge.units.Count == 0)
            return Result.Fail("An all units fee charge must be assigned to at least one active unit.");

        return feeCharge;
    }

    internal static FeeCharge CreateFromRecurring(RecurringFee recurringFee, DateOnly occurrence, IReadOnlyCollection<Unit> chargedUnits,
        string createdBy)
    {
        var month = occurrence.ToString("MMMM", CultureInfo.InvariantCulture);
        var feeCharge = new FeeCharge(recurringFee.Amount, occurrence, $"{month} {recurringFee.Description}", recurringFee.Category,
            recurringFee.Scope, DateTime.UtcNow, createdBy)
        {
            RecurringFeeId = recurringFee.Id,
            OccurrenceDate = occurrence
        };

        feeCharge.units.AddRange(chargedUnits);
        return feeCharge;
    }

    public void UpdateDetails(decimal amount, DateOnly dueDate, string description, ChargeCategory category, ChargeScope scope,
        Unit? unit, string modifiedBy, IReadOnlyCollection<Unit>? allUnits = null)
    {
        DueDate = dueDate;
        Description = description;
        Category = category;
        Scope = scope;
        Amount = amount;

        // Editing an old charge must not take it off a unit that was active when it was billed.
        var alreadyBilled = units.Select(u => u.Id).ToHashSet();
        units.Clear();

        if (scope == ChargeScope.SpecificUnit && unit is not null)
            units.Add(unit);
        else if (scope == ChargeScope.AllUnits && allUnits is not null)
            units.AddRange(allUnits.Where(u => u.IsActive || alreadyBilled.Contains(u.Id)).DistinctBy(u => u.Id));

        LastModifiedAtUtc = DateTime.UtcNow;
        LastModifiedBy = modifiedBy;
    }
}

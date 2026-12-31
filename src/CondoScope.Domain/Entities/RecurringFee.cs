using CondoScope.Domain.Common;
using CondoScope.Domain.Enums;
using FluentResults;

namespace CondoScope.Domain.Entities;

/// <summary>Posts a fee charge for each due date. Changing it never changes charges already posted.</summary>
public class RecurringFee : BaseAuditableEntity
{
    /// <summary>How long before its due date a charge is posted. It does not count towards a balance until it is due.</summary>
    public const int DaysPostedEarly = 7;

    private RecurringFee()
    {
        Description = null!;
    }

    private RecurringFee(DateTime createdAt, string createdBy) : base(Ulid.NewUlid(), createdAt, createdBy)
    {
        Description = null!;
    }

    public string Description { get; private set; }
    public decimal Amount { get; private set; }
    public ChargeCategory Category { get; private set; }
    public RecurrenceFrequency Frequency { get; private set; }
    public DateOnly StartDate { get; private set; }

    /// <summary>Last day a charge can fall due. Null means no end.</summary>
    public DateOnly? EndDate { get; private set; }

    /// <summary>Due date of the last charge posted. A charge the user deletes is not posted again.</summary>
    public DateOnly? PostedThrough { get; private set; }

    /// <summary>The one unit charged. Null means every active unit.</summary>
    public Ulid? UnitId { get; private set; }
    public Unit? Unit { get; private set; }

    public ChargeScope Scope => UnitId is null ? ChargeScope.AllUnits : ChargeScope.SpecificUnit;
    public bool HasPosted => PostedThrough is not null;
    public bool IsEnded => NextChargeDate is null;

    public DateOnly? NextChargeDate
    {
        get
        {
            // Count from StartDate each time: Jan 31 -> Feb 28 -> Mar 31. Stepping from Feb 28 would drift to Mar 28.
            var next = StartDate;
            for (var step = 1; next <= PostedThrough; step++)
                next = StartDate.AddMonths(step * (int)Frequency);

            return next > EndDate ? null : next;
        }
    }

    public static Result<RecurringFee> Create(string description, decimal amount, ChargeCategory category, RecurrenceFrequency frequency,
        DateOnly startDate, DateOnly? endDate, Ulid? unitId, string createdBy)
    {
        var validation = Validate(description, amount, startDate, endDate);
        if (validation.IsFailed)
            return Result.Fail<RecurringFee>(validation.Errors);

        var recurringFee = new RecurringFee(DateTime.UtcNow, createdBy);
        recurringFee.SetDetails(description, amount, category, frequency, startDate, endDate, unitId);
        return recurringFee;
    }

    /// <summary>Creates every charge due up to the given date that has not been posted yet.</summary>
    public IReadOnlyList<FeeCharge> PostDue(DateOnly through, IReadOnlyCollection<Unit> allUnits, string postedBy)
    {
        var chargedUnits = allUnits.Where(u => u.IsActive && (UnitId is null || u.Id == UnitId)).ToList();
        if (chargedUnits.Count == 0)
            return [];

        var charges = new List<FeeCharge>();
        while (NextChargeDate is { } dueDate && dueDate <= through)
        {
            charges.Add(FeeCharge.CreateFromRecurring(this, dueDate, chargedUnits, postedBy));
            PostedThrough = dueDate;
        }

        return charges;
    }

    public Result Update(string description, decimal amount, ChargeCategory category, RecurrenceFrequency frequency,
        DateOnly startDate, DateOnly? endDate, Ulid? unitId, string modifiedBy)
    {
        // Reopening would bill every month missed since it ended.
        if (IsEnded)
            return Result.Fail("This recurring fee has ended. Create a new one instead.");

        if (HasPosted && (startDate != StartDate || frequency != Frequency))
            return Result.Fail("The first charge and frequency cannot change once charges have posted. End this fee and create a new one.");

        var validation = Validate(description, amount, startDate, endDate);
        if (validation.IsFailed)
            return validation;

        SetDetails(description, amount, category, frequency, startDate, endDate, unitId);
        LastModifiedAtUtc = DateTime.UtcNow;
        LastModifiedBy = modifiedBy;
        return Result.Ok();
    }

    private static Result Validate(string description, decimal amount, DateOnly startDate, DateOnly? endDate)
    {
        if (string.IsNullOrWhiteSpace(description))
            return Result.Fail("A recurring fee must have a description.");

        if (amount <= 0)
            return Result.Fail("A recurring fee must be more than zero.");

        if (endDate < startDate)
            return Result.Fail("The end date cannot be before the first charge.");

        return Result.Ok();
    }

    private void SetDetails(string description, decimal amount, ChargeCategory category, RecurrenceFrequency frequency,
        DateOnly startDate, DateOnly? endDate, Ulid? unitId)
    {
        Description = description.Trim();
        Amount = amount;
        Category = category;
        Frequency = frequency;
        StartDate = startDate;
        EndDate = endDate;
        UnitId = unitId;
    }
}

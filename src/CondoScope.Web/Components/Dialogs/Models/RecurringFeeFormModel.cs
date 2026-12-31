using System.ComponentModel.DataAnnotations;
using CondoScope.Application.FeeCharges;
using CondoScope.Application.RecurringFees;
using CondoScope.Domain.Entities;
using CondoScope.Domain.Enums;

namespace CondoScope.Web.Components.Dialogs.Models;

public class RecurringFeeFormModel : IValidatableObject
{
    public const string AllUnits = "all";

    [Required(ErrorMessage = "Description is required.")]
    [StringLength(200)]
    public string Description { get; set; } = string.Empty;

    [Range(0.01, 1_000_000, ErrorMessage = "Amount must be more than zero.")]
    public decimal Amount { get; set; }

    public ChargeCategory Category { get; set; }
    public RecurrenceFrequency Frequency { get; set; } = RecurrenceFrequency.Monthly;

    /// <summary>A unit ID, or <see cref="AllUnits"/>.</summary>
    public string AppliesTo { get; set; } = AllUnits;

    [Required(ErrorMessage = "First charge is required.")]
    public DateTime? StartDate { get; set; } = DefaultStartDate();

    public DateTime? EndDate { get; set; }

    public string? UnitId => AppliesTo == AllUnits ? null : AppliesTo;

    public static RecurringFeeFormModel From(RecurringFeeDto fee) => new()
    {
        Description = fee.Description,
        Amount = fee.Amount,
        Category = fee.Category,
        Frequency = fee.Frequency,
        AppliesTo = fee.UnitId ?? AllUnits,
        StartDate = fee.StartDate.ToDateTime(TimeOnly.MinValue),
        EndDate = fee.EndDate?.ToDateTime(TimeOnly.MinValue)
    };

    // The next 1st that is still far enough away not to post as soon as the fee is saved.
    private static DateTime DefaultStartDate()
    {
        var postingThrough = DateTime.Today.AddDays(RecurringFee.DaysPostedEarly);
        return new DateTime(postingThrough.Year, postingThrough.Month, 1).AddMonths(1);
    }

    /// <summary>Existing charges of the same category, from the first charge's month on, for the same units.</summary>
    public IReadOnlyList<FeeChargeDto> FindDuplicates(IEnumerable<FeeChargeDto> charges)
    {
        if (StartDate is not { } start)
            return [];

        var startOfMonth = new DateOnly(start.Year, start.Month, 1);
        return charges
            .Where(c => c.Category == Category && c.DueDate >= startOfMonth)
            .Where(c => UnitId is null || c.Scope == ChargeScope.AllUnits || c.Units.Any(u => u.UnitId == UnitId))
            .OrderBy(c => c.DueDate)
            .ToList();
    }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EndDate < StartDate)
            yield return new ValidationResult("The end date cannot be before the first charge.", [nameof(EndDate)]);
    }
}

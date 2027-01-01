namespace CondoScope.Domain.Entities;

/// <summary>One owner's share of a unit's history. Worked out from dates when read, never stored.</summary>
/// <param name="From">First day that is theirs. DateOnly.MinValue for the first owner.</param>
/// <param name="To">The day the next owner took over, which is not theirs. Null for the current owner.</param>
public sealed record UnitAccount(Unit Unit, Owner? Owner, DateOnly From, DateOnly? To,
    IReadOnlyList<FeeCharge> FeeCharges, IReadOnlyList<Payment> Payments)
{
    public bool IsCurrent => To is null;

    public bool Covers(DateOnly date) => date >= From && (To is null || date < To);
}

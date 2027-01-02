using FluentResults;
using MediatR;

namespace CondoScope.Application.Units.Queries.GetUnitAccounts;

/// <summary>A charge (positive) or a payment (negative) in an owner's account.</summary>
public record AccountEntry(DateOnly Date, decimal Amount);

/// <param name="To">The day they stopped owning the unit. Null for the current owner.</param>
/// <param name="Balance">What they owe today. Negative is a credit.</param>
public record UnitAccountDto(string UnitId, string OwnerId, string OwnerName, DateOnly? To, decimal Balance,
    IReadOnlyList<AccountEntry>? Entries = null)
{
    /// <summary>What they would be left owing if the unit changed hands on this date.</summary>
    public decimal BalanceBefore(DateOnly closing) => (Entries ?? []).Where(e => e.Date < closing).Sum(e => e.Amount);
}

/// <summary>Every owner, past and present, of every unit, oldest first within a unit.</summary>
public record GetUnitAccountsQuery : IRequest<Result<IReadOnlyList<UnitAccountDto>>>;

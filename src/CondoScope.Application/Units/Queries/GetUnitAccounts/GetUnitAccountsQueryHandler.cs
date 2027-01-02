using CondoScope.Domain.Entities;
using CondoScope.Application.Common.Interfaces;
using CondoScope.Application.Ledger;
using FluentResults;
using FluentResults.Extensions;
using MediatR;

namespace CondoScope.Application.Units.Queries.GetUnitAccounts;

internal class GetUnitAccountsQueryHandler(IUnitsRepository unitsRepository)
    : IRequestHandler<GetUnitAccountsQuery, Result<IReadOnlyList<UnitAccountDto>>>
{
    public async Task<Result<IReadOnlyList<UnitAccountDto>>> Handle(GetUnitAccountsQuery request, CancellationToken cancellationToken) =>
        await unitsRepository.GetAllWithDetailsAsync(cancellationToken)
            .Map(units =>
            {
                var today = DateOnly.FromDateTime(DateTime.Today);
                return (IReadOnlyList<UnitAccountDto>)units
                    .SelectMany(unit => unit.Accounts())
                    .Where(account => account.Owner is not null)
                    .Select(account => new UnitAccountDto(account.Unit.Id.ToString(), account.Owner!.Id.ToString(), account.Owner.Name,
                        account.To, LedgerMapper.ForYear(account, today.Year, today).Balance, Entries(account, today)))
                    .ToList();
            });

    // A payment that names this owner stays theirs whatever the closing date, so it is dated before everything.
    private static List<AccountEntry> Entries(UnitAccount account, DateOnly today) =>
    [
        .. account.FeeCharges.Select(fc => new AccountEntry(fc.DueDate, fc.Amount)),
        .. account.Payments.Where(p => p.PaymentDate <= today)
            .Select(p => new AccountEntry(p.OwnerId == account.Owner!.Id ? DateOnly.MinValue : p.PaymentDate, -p.Amount))
    ];
}

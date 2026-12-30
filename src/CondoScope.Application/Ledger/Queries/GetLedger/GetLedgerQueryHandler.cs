using CondoScope.Application.Common.Interfaces;
using CondoScope.Application.Common.Mapping;
using FluentResults;
using FluentResults.Extensions;
using MediatR;

namespace CondoScope.Application.Ledger.Queries.GetLedger;

internal class GetLedgerQueryHandler(IUnitsRepository unitsRepository, IMapper mapper) : IRequestHandler<GetLedgerQuery, Result<IEnumerable<LedgerDTO>>>
{
    public async Task<Result<IEnumerable<LedgerDTO>>> Handle(GetLedgerQuery request, CancellationToken cancellationToken) =>
        await unitsRepository.GetAllWithDetailsAsync(cancellationToken)
            .Map(units => request.Year is { } year
                ? units.Select(unit => LedgerMapper.ForYear(unit, year, DateOnly.FromDateTime(DateTime.Today))).ToList()
                : mapper.Map<LedgerDTO>(units));
}

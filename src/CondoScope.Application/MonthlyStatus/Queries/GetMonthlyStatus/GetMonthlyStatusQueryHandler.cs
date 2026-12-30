using CondoScope.Application.Common.Interfaces;
using CondoScope.Application.Common.Mapping;
using FluentResults;
using FluentResults.Extensions;
using MediatR;

namespace CondoScope.Application.MonthlyStatus.Queries.GetMonthlyStatus;

internal class GetMonthlyStatusQueryHandler(IUnitsRepository unitsRepository, IMapper mapper) : IRequestHandler<GetMonthlyStatusQuery, Result<IEnumerable<OwnerMonthlyStatusDto>>>
{
    public async Task<Result<IEnumerable<OwnerMonthlyStatusDto>>> Handle(GetMonthlyStatusQuery request, CancellationToken cancellationToken) =>
        await unitsRepository.GetAllWithDetailsAsync(cancellationToken)
            .Map(units => request.Year is { } year
                ? units.Select(unit => MonthlyStatusMapper.ForYear(unit, year, DateOnly.FromDateTime(DateTime.Today))).ToList()
                : mapper.Map<OwnerMonthlyStatusDto>(units));
}

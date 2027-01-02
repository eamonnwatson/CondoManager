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
            .Map(units =>
            {
                var accounts = units.SelectMany(u => u.Accounts()).ToList();
                return request.Year is { } year
                    ? MonthlyStatusMapper.ForYear(accounts, year, DateOnly.FromDateTime(DateTime.Today))
                    : mapper.Map<OwnerMonthlyStatusDto>(accounts);
            });
}

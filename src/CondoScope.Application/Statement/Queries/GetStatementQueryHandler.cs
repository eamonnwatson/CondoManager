using CondoScope.Application.Common.Interfaces;
using CondoScope.Application.Common.Mapping;
using FluentResults;
using FluentResults.Extensions;
using MediatR;

namespace CondoScope.Application.Statement.Queries;

internal class GetStatementQueryHandler(IUnitsRepository unitsRepository, IMapper mapper) : IRequestHandler<GetStatementQuery, Result<StatementDto>>
{
    public Task<Result<StatementDto>> Handle(GetStatementQuery request, CancellationToken cancellationToken) =>
        unitsRepository.GetByIdWithDetailsAsync(Ulid.Parse(request.UnitId), cancellationToken)
            .Map(unit =>
            {
                var history = mapper.Map<StatementDto>(unit);
                return request.Year is { } year
                    ? StatementYear.Apply(history, year, DateOnly.FromDateTime(DateTime.Today))
                    : history;
            });

}

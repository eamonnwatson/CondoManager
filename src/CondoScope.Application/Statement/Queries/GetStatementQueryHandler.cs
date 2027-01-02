using CondoScope.Application.Common;
using CondoScope.Application.Common.Errors;
using CondoScope.Application.Common.Interfaces;
using CondoScope.Application.Common.Mapping;
using FluentResults;
using FluentResults.Extensions;
using MediatR;
using Unit = CondoScope.Domain.Entities.Unit;

namespace CondoScope.Application.Statement.Queries;

internal class GetStatementQueryHandler(IUnitsRepository unitsRepository, IMapper mapper) : IRequestHandler<GetStatementQuery, Result<StatementDto>>
{
    public Task<Result<StatementDto>> Handle(GetStatementQuery request, CancellationToken cancellationToken) =>
        unitsRepository.GetByIdWithDetailsAsync(Ulid.Parse(request.UnitId), cancellationToken)
            .Bind(unit => Build(unit, request));

    private Result<StatementDto> Build(Unit unit, GetStatementQuery request)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var asOf = request.Year is { } reportYear ? ReportingYear.AsOf(reportYear, today) : today;
        var accounts = unit.Accounts();

        // No owner asked for: whoever had the unit at the end of the period.
        var account = request.OwnerId is null
            ? accounts.First(a => a.Covers(asOf))
            : accounts.FirstOrDefault(a => a.Owner?.Id.ToString() == request.OwnerId);
        if (account is null)
            return Result.Fail<StatementDto>(new NotFoundError("That owner has no account on this unit."));

        var history = mapper.Map<StatementDto>(account);
        return request.Year is { } year ? StatementYear.Apply(history, year, today) : history;
    }
}

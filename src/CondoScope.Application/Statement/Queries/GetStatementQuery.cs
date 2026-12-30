using FluentResults;
using MediatR;

namespace CondoScope.Application.Statement.Queries;

public record GetStatementQuery(string UnitId, int? Year = null) : IRequest<Result<StatementDto>>;

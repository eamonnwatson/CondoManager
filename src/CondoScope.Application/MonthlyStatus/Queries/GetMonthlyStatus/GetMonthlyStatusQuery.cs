using FluentResults;
using MediatR;

namespace CondoScope.Application.MonthlyStatus.Queries.GetMonthlyStatus;

public record GetMonthlyStatusQuery(int? Year = null) : IRequest<Result<IEnumerable<OwnerMonthlyStatusDto>>>;

using FluentResults;
using MediatR;

namespace CondoScope.Application.MonthlyStatus.Queries.GetMonthlyStatus;

public record GetMonthlyStatusQuery : IRequest<Result<IEnumerable<OwnerMonthlyStatusDto>>>;

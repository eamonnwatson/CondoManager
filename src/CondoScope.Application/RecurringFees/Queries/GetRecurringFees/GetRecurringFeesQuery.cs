using FluentResults;
using MediatR;

namespace CondoScope.Application.RecurringFees.Queries;

public record GetRecurringFeesQuery : IRequest<Result<IEnumerable<RecurringFeeDto>>>;

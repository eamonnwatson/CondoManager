using CondoScope.Application.Common.Interfaces;
using CondoScope.Application.Common.Mapping;
using FluentResults;
using FluentResults.Extensions;
using MediatR;

namespace CondoScope.Application.RecurringFees.Queries;

internal class GetRecurringFeesQueryHandler(IRecurringFeeRepository recurringFeeRepository, IMapper mapper) : IRequestHandler<GetRecurringFeesQuery, Result<IEnumerable<RecurringFeeDto>>>
{
    public async Task<Result<IEnumerable<RecurringFeeDto>>> Handle(GetRecurringFeesQuery request, CancellationToken cancellationToken) =>
        await recurringFeeRepository.GetAllAsync(cancellationToken)
            .Map(mapper.Map<RecurringFeeDto>);
}

using CondoScope.Application.Common.Interfaces;
using FluentResults;
using FluentResults.Extensions;
using MediatR;

namespace CondoScope.Application.Years.Queries.GetActivityYears;

internal class GetActivityYearsQueryHandler(IUnitsRepository unitsRepository)
    : IRequestHandler<GetActivityYearsQuery, Result<IReadOnlyList<int>>>
{
    public async Task<Result<IReadOnlyList<int>>> Handle(GetActivityYearsQuery request, CancellationToken cancellationToken) =>
        await unitsRepository.GetAllWithDetailsAsync(cancellationToken)
            .Map(units =>
            {
                var currentYear = DateTime.Today.Year;
                var firstYear = units
                    .SelectMany(u => u.FeeCharges.Select(f => f.DueDate.Year).Concat(u.Payments.Select(p => p.PaymentDate.Year)))
                    .Append(currentYear)
                    .Min();

                return (IReadOnlyList<int>)Enumerable.Range(firstYear, currentYear - firstYear + 1).Reverse().ToList();
            });
}

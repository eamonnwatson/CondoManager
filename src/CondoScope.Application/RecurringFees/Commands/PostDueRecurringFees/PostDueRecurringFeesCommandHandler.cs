using CondoScope.Application.Common.Interfaces;
using CondoScope.Domain.Entities;
using FluentResults;
using MediatR;

namespace CondoScope.Application.RecurringFees.Commands;

internal class PostDueRecurringFeesCommandHandler(IRecurringFeeRepository recurringFeeRepository, IUnitsRepository unitsRepository) : IRequestHandler<PostDueRecurringFeesCommand, Result<int>>
{
    public async Task<Result<int>> Handle(PostDueRecurringFeesCommand request, CancellationToken cancellationToken)
    {
        var recurringFees = await recurringFeeRepository.GetAllAsync(cancellationToken);
        if (recurringFees.IsFailed)
            return Result.Fail<int>(recurringFees.Errors);

        var units = await unitsRepository.GetAllWithCurrentOwnerAsync(cancellationToken);
        if (units.IsFailed)
            return Result.Fail<int>(units.Errors);

        var through = request.Today.AddDays(RecurringFee.DaysPostedEarly);
        var charges = recurringFees.Value
            .SelectMany(rf => rf.PostDue(through, units.Value, "System"))
            .ToList();
        if (charges.Count == 0)
            return Result.Ok(0);

        var saved = await recurringFeeRepository.PostChargesAsync(charges, cancellationToken);
        return saved.IsFailed ? Result.Fail<int>(saved.Errors) : Result.Ok(charges.Count);
    }
}

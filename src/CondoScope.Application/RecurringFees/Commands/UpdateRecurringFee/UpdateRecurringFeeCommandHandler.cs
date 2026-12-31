using CondoScope.Application.Common.Interfaces;
using FluentResults;
using MediatR;

namespace CondoScope.Application.RecurringFees.Commands;

internal class UpdateRecurringFeeCommandHandler(IRecurringFeeRepository recurringFeeRepository) : IRequestHandler<UpdateRecurringFeeCommand, Result>
{
    public async Task<Result> Handle(UpdateRecurringFeeCommand request, CancellationToken cancellationToken)
    {
        if (!Ulid.TryParse(request.RecurringFeeId, out var recurringFeeId))
            return Result.Fail("Invalid Recurring Fee Id.");

        var recurringFee = await recurringFeeRepository.GetByIdAsync(recurringFeeId, cancellationToken);
        if (recurringFee.IsFailed)
            return Result.Fail(recurringFee.Errors);

        var updated = recurringFee.Value.Update(
            description: request.Description,
            amount: request.Amount,
            category: request.Category,
            frequency: request.Frequency,
            startDate: request.StartDate,
            endDate: request.EndDate,
            unitId: request.UnitId is null ? null : Ulid.Parse(request.UnitId),
            modifiedBy: "System");

        return updated.IsFailed
            ? updated
            : await recurringFeeRepository.UpdateAsync(recurringFee.Value, DateOnly.FromDateTime(DateTime.Today), cancellationToken);
    }
}

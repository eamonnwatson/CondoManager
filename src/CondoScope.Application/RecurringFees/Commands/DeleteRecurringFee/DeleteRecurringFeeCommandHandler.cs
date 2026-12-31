using CondoScope.Application.Common.Interfaces;
using FluentResults;
using MediatR;

namespace CondoScope.Application.RecurringFees.Commands;

internal class DeleteRecurringFeeCommandHandler(IRecurringFeeRepository recurringFeeRepository) : IRequestHandler<DeleteRecurringFeeCommand, Result>
{
    public async Task<Result> Handle(DeleteRecurringFeeCommand request, CancellationToken cancellationToken)
    {
        if (!Ulid.TryParse(request.RecurringFeeId, out var recurringFeeId))
            return Result.Fail("Invalid Recurring Fee Id.");

        var recurringFee = await recurringFeeRepository.GetByIdAsync(recurringFeeId, cancellationToken);
        return recurringFee.IsFailed
            ? Result.Fail(recurringFee.Errors)
            : await recurringFeeRepository.DeleteAsync(recurringFee.Value, DateOnly.FromDateTime(DateTime.Today), cancellationToken);
    }
}

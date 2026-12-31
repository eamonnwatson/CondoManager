using CondoScope.Application.Common.Interfaces;
using CondoScope.Domain.Entities;
using FluentResults;
using MediatR;

namespace CondoScope.Application.RecurringFees.Commands;

internal class CreateRecurringFeeCommandHandler(IRecurringFeeRepository recurringFeeRepository) : IRequestHandler<CreateRecurringFeeCommand, Result>
{
    public async Task<Result> Handle(CreateRecurringFeeCommand request, CancellationToken cancellationToken)
    {
        // Every missed month posts at once, so a mistyped year would bill owners for years of fees.
        if (request.StartDate < DateOnly.FromDateTime(DateTime.Today).AddYears(-1))
            return Result.Fail("The first charge cannot be more than a year ago.");

        var recurringFee = RecurringFee.Create(
            description: request.Description,
            amount: request.Amount,
            category: request.Category,
            frequency: request.Frequency,
            startDate: request.StartDate,
            endDate: request.EndDate,
            unitId: request.UnitId is null ? null : Ulid.Parse(request.UnitId),
            createdBy: "System");

        return recurringFee.IsFailed
            ? Result.Fail(recurringFee.Errors)
            : await recurringFeeRepository.AddAsync(recurringFee.Value, cancellationToken);
    }
}

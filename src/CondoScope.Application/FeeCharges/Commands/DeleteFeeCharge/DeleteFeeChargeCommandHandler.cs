using CondoScope.Application.Common.Interfaces;
using FluentResults;
using MediatR;

namespace CondoScope.Application.FeeCharges.Commands;

internal class DeleteFeeChargeCommandHandler(IFeeChargeRepository feeChargeRepository) : IRequestHandler<DeleteFeeChargeCommand, Result>
{
    public async Task<Result> Handle(DeleteFeeChargeCommand request, CancellationToken cancellationToken)
    {
        if (!Ulid.TryParse(request.FeeChargeId, out var feeChargeId))
            return Result.Fail("Invalid Fee Charge Id.");

        var feeChargeResult = await feeChargeRepository.GetByIdAsync(feeChargeId, cancellationToken);
        if (feeChargeResult.IsFailed)
            return Result.Fail(feeChargeResult.Errors);

        return await feeChargeRepository.DeleteAsync(feeChargeResult.Value, cancellationToken);
    }
}

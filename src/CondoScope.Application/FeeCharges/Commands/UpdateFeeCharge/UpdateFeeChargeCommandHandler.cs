using CondoScope.Application.Common.Interfaces;
using CondoScope.Application.Common.Mapping;
using CondoScope.Domain.Enums;
using FluentResults;
using FluentResults.Extensions;
using MediatR;

namespace CondoScope.Application.FeeCharges.Commands;

internal class UpdateFeeChargeCommandHandler(IFeeChargeRepository feeChargeRepository, IUnitsRepository unitsRepository, IMapper mapper) : IRequestHandler<UpdateFeeChargeCommand, Result<FeeChargeDto>>
{
    public async Task<Result<FeeChargeDto>> Handle(UpdateFeeChargeCommand request, CancellationToken cancellationToken)
    {
        if (!Ulid.TryParse(request.FeeChargeId, out var feeChargeId))
            return Result.Fail<FeeChargeDto>("Invalid Fee Charge Id.");

        var feeChargeResult = await feeChargeRepository.GetByIdAsync(feeChargeId, cancellationToken);
        if (feeChargeResult.IsFailed)
            return Result.Fail<FeeChargeDto>(feeChargeResult.Errors);

        var unitsResult = await unitsRepository.GetAllWithCurrentOwnerAsync(cancellationToken);
        if (unitsResult.IsFailed)
            return Result.Fail<FeeChargeDto>(unitsResult.Errors);

        var unit = request.Scope == ChargeScope.SpecificUnit
            ? unitsResult.Value.SingleOrDefault(u => u.Id.ToString() == request.UnitId)
            : null;
        if (request.Scope == ChargeScope.SpecificUnit && unit is null)
            return Result.Fail<FeeChargeDto>("A valid unit is required for a specific unit fee charge.");

        var feeCharge = feeChargeResult.Value;
        feeCharge.UpdateDetails(request.Amount, request.DueDate, request.Description, request.Category, request.Scope,
            unit, "System", unitsResult.Value);

        return await feeChargeRepository.UpdateAsync(feeCharge, cancellationToken)
            .Map(mapper.Map<FeeChargeDto>);
    }
}

using CondoScope.Application.Common.Interfaces;
using FluentResults;
using FluentResults.Extensions;
using MediatR;
using Unit = CondoScope.Domain.Entities.Unit;

namespace CondoScope.Application.Units.Commands;

internal class UpdateUnitCommandHandler(IUnitsRepository unitsRepository) : IRequestHandler<UpdateUnitCommand, Result<UnitDto>>
{
    public async Task<Result<UnitDto>> Handle(UpdateUnitCommand request, CancellationToken cancellationToken)
    {
        var unitResult = await unitsRepository.GetByIdWithDetailsAsync(Ulid.Parse(request.UnitId), cancellationToken);
        if (unitResult.IsFailed)
            return Result.Fail(unitResult.Errors);

        unitResult.Value.UpdateDetails(request.UnitNumber, request.Address, "System");

        return await unitsRepository.UpdateAsync(unitResult.Value, cancellationToken)
            .Map(unit => new UnitDto(unit.Id.ToString(), unit.UnitNumber, unit.Address, unit.CurrentOwner?.Id.ToString() ?? string.Empty, unit.CurrentOwner?.Name ?? string.Empty));
    }
}

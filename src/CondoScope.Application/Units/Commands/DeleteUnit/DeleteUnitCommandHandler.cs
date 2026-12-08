using CondoScope.Application.Common.Interfaces;
using FluentResults;
using FluentResults.Extensions;
using MediatR;

namespace CondoScope.Application.Units.Commands;

internal class DeleteUnitCommandHandler(IUnitsRepository unitsRepository) : IRequestHandler<DeleteUnitCommand, Result>
{
    public async Task<Result> Handle(DeleteUnitCommand request, CancellationToken cancellationToken)
    {
        var unitResult = await unitsRepository.GetByIdWithDetailsAsync(Ulid.Parse(request.UnitId), cancellationToken);
        if (unitResult.IsFailed)
            return Result.Fail(unitResult.Errors);

        unitResult.Value.Deactivate("System");

        var updateResult = await unitsRepository.UpdateAsync(unitResult.Value, cancellationToken);
        return updateResult.IsFailed ? Result.Fail(updateResult.Errors) : Result.Ok();
    }
}

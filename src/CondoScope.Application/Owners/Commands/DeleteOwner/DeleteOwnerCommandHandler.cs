using CondoScope.Application.Common.Interfaces;
using FluentResults;
using MediatR;

namespace CondoScope.Application.Owners.Commands;

internal class DeleteOwnerCommandHandler(IOwnersRepository ownersRepository, IUnitsRepository unitsRepository)
    : IRequestHandler<DeleteOwnerCommand, Result>
{
    public async Task<Result> Handle(DeleteOwnerCommand request, CancellationToken cancellationToken)
    {
        if (!Ulid.TryParse(request.OwnerId, out var ownerId))
            return Result.Fail("Invalid Owner Id.");

        var ownerResult = await ownersRepository.GetByIdAsync(ownerId, cancellationToken);
        if (ownerResult.IsFailed)
            return Result.Fail(ownerResult.Errors);

        var owner = ownerResult.Value;
        if (owner.UnitOwner is { } ownership)
        {
            var unitResult = await unitsRepository.GetByIdWithDetailsAsync(ownership.UnitId, cancellationToken);
            if (unitResult.IsFailed)
                return Result.Fail(unitResult.Errors);

            var released = unitResult.Value.ReleaseOwner(owner.Id, "System");
            if (released.IsFailed)
                return released;
        }

        return await ownersRepository.DeleteAsync(owner, cancellationToken);
    }
}

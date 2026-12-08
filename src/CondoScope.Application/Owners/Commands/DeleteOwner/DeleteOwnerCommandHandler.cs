using CondoScope.Application.Common.Interfaces;
using FluentResults;
using MediatR;

namespace CondoScope.Application.Owners.Commands;

internal class DeleteOwnerCommandHandler(IOwnersRepository ownersRepository) : IRequestHandler<DeleteOwnerCommand, Result>
{
    public async Task<Result> Handle(DeleteOwnerCommand request, CancellationToken cancellationToken)
    {
        if (!Ulid.TryParse(request.OwnerId, out var ownerId))
            return Result.Fail("Invalid Owner Id.");

        var ownerResult = await ownersRepository.GetByIdAsync(ownerId, cancellationToken);
        if (ownerResult.IsFailed)
            return Result.Fail(ownerResult.Errors);

        return await ownersRepository.DeleteAsync(ownerResult.Value, cancellationToken);
    }
}

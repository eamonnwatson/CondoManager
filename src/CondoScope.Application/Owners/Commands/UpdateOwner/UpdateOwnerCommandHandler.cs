using CondoScope.Application.Common.Interfaces;
using CondoScope.Application.Common.Mapping;
using CondoScope.Domain.ValueObjects;
using FluentResults;
using FluentResults.Extensions;
using MediatR;

namespace CondoScope.Application.Owners.Commands;

internal class UpdateOwnerCommandHandler(IOwnersRepository ownersRepository, IMapper mapper) : IRequestHandler<UpdateOwnerCommand, Result<OwnerDto>>
{
    public async Task<Result<OwnerDto>> Handle(UpdateOwnerCommand request, CancellationToken cancellationToken)
    {
        if (!Ulid.TryParse(request.OwnerId, out var ownerId))
            return Result.Fail<OwnerDto>("Invalid Owner Id.");

        var emailResult = string.IsNullOrWhiteSpace(request.EmailAddress)
            ? Result.Ok<Email?>(null)
            : Email.Create(request.EmailAddress).Map(email => (Email?)email);
        var phoneResult = string.IsNullOrWhiteSpace(request.PhoneNumber)
            ? Result.Ok<PhoneNumber?>(null)
            : PhoneNumber.Create(request.PhoneNumber).Map(phone => (PhoneNumber?)phone);

        var contactResult = Result.Merge(emailResult, phoneResult)
            .Bind(() => Result.Ok((emailResult.Value, phoneResult.Value)));
        if (contactResult.IsFailed)
            return Result.Fail<OwnerDto>(contactResult.Errors);

        var ownerResult = await ownersRepository.GetByIdAsync(ownerId, cancellationToken);
        if (ownerResult.IsFailed)
            return Result.Fail<OwnerDto>(ownerResult.Errors);

        ownerResult.Value.UpdateDetails(request.Name, contactResult.Value.Item1, contactResult.Value.Item2, "System");

        return await ownersRepository.UpdateAsync(ownerResult.Value, cancellationToken)
            .Map(mapper.Map<OwnerDto>);
    }
}

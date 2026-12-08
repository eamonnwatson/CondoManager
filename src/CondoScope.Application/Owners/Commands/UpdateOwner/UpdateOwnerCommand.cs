using FluentResults;
using MediatR;

namespace CondoScope.Application.Owners.Commands;

public record UpdateOwnerCommand(string OwnerId, string Name, string? EmailAddress, string? PhoneNumber) : IRequest<Result<OwnerDto>>;

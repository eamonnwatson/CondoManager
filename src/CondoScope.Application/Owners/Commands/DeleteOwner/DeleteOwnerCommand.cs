using FluentResults;
using MediatR;

namespace CondoScope.Application.Owners.Commands;

public record DeleteOwnerCommand(string OwnerId) : IRequest<Result>;

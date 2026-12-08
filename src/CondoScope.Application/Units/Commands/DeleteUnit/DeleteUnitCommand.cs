using FluentResults;
using MediatR;

namespace CondoScope.Application.Units.Commands;

public record DeleteUnitCommand(string UnitId) : IRequest<Result>;

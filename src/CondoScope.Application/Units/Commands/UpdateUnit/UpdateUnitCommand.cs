using FluentResults;
using MediatR;

namespace CondoScope.Application.Units.Commands;

public record UpdateUnitCommand(string UnitId, string UnitNumber, string Address) : IRequest<Result<UnitDto>>;

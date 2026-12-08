using FluentResults;
using MediatR;

namespace CondoScope.Application.FeeCharges.Commands;

public record DeleteFeeChargeCommand(string FeeChargeId) : IRequest<Result>;

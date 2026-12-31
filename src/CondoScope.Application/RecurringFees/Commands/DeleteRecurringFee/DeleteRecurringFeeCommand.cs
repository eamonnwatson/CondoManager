using FluentResults;
using MediatR;

namespace CondoScope.Application.RecurringFees.Commands;

public record DeleteRecurringFeeCommand(string RecurringFeeId) : IRequest<Result>;

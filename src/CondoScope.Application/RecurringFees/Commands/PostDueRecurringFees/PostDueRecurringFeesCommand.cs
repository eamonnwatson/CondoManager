using FluentResults;
using MediatR;

namespace CondoScope.Application.RecurringFees.Commands;

/// <summary>Posts every recurring charge due up to a week from today and returns how many were posted. Safe to run at any time.</summary>
public record PostDueRecurringFeesCommand(DateOnly Today) : IRequest<Result<int>>;

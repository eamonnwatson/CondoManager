using CondoScope.Domain.Enums;
using FluentResults;
using MediatR;

namespace CondoScope.Application.RecurringFees.Commands;

/// <param name="UnitId">Null charges every unit.</param>
public record CreateRecurringFeeCommand(string Description, decimal Amount, ChargeCategory Category, RecurrenceFrequency Frequency,
    DateOnly StartDate, DateOnly? EndDate, string? UnitId) : IRequest<Result>;

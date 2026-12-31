using CondoScope.Domain.Enums;
using FluentResults;
using MediatR;

namespace CondoScope.Application.RecurringFees.Commands;

/// <summary>Also ends a fee: set EndDate to the last day it should charge.</summary>
/// <param name="UnitId">Null charges every unit.</param>
public record UpdateRecurringFeeCommand(string RecurringFeeId, string Description, decimal Amount, ChargeCategory Category,
    RecurrenceFrequency Frequency, DateOnly StartDate, DateOnly? EndDate, string? UnitId) : IRequest<Result>;
